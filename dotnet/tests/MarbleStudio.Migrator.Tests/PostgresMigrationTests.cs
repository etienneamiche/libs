using DbUp;
using Npgsql;
using Shouldly;

namespace MarbleStudio.Migrator.Tests;

/// <summary>
/// Real runs against a local PostgreSQL server, given by MIGRATOR_TEST_CONNECTION_STRING (a user allowed to create
/// databases). Each test works in its own throwaway database. Skipped when the variable is not set.
/// </summary>
public sealed class PostgresMigrationTests : IDisposable
{
    private const string ServerVariable = "MIGRATOR_TEST_CONNECTION_STRING";
    private readonly string? _connectionString;

    public PostgresMigrationTests()
    {
        var server = Environment.GetEnvironmentVariable(ServerVariable);
        if (!string.IsNullOrWhiteSpace(server))
        {
            _connectionString = new NpgsqlConnectionStringBuilder(server) { Database = $"migrator_test_{Guid.NewGuid():N}", Pooling = false }.ConnectionString;
        }
    }

    [Fact]
    public void Run_WhenScriptsArePending_AppliesThemInOrderAndJournalsThem()
    {
        using var folder = new ScriptFolder()
            .With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int PRIMARY KEY);")
            .With("0002.12.add-status.sql", "ALTER TABLE invoice ADD COLUMN status text NOT NULL DEFAULT 'draft';");

        var code = Migrate(folder, out var output);

        code.ShouldBe(MigratorApp.Success, output);
        Scalar("SELECT count(*) FROM information_schema.columns WHERE table_name = 'invoice'").ShouldBe(2L);
        Journal().ShouldBe(["0001.10.create-invoice.sql", "0002.12.add-status.sql"]);
    }

    [Fact]
    public void Run_WhenRunAgain_AppliesOnlyTheNewScripts()
    {
        using var folder = new ScriptFolder().With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int PRIMARY KEY);");
        Migrate(folder, out _).ShouldBe(MigratorApp.Success);

        folder.With("0002.12.create-customer.sql", "CREATE TABLE customer (id int PRIMARY KEY);");
        var code = Migrate(folder, out var output);

        code.ShouldBe(MigratorApp.Success, output);
        output.ShouldNotContain("Executing Database Server script '0001.10.create-invoice.sql'");
        Journal().ShouldBe(["0001.10.create-invoice.sql", "0002.12.create-customer.sql"]);
    }

    [Fact]
    public void Run_WhenAScriptFails_RollsItBackAndStops()
    {
        using var folder = new ScriptFolder()
            .With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int PRIMARY KEY);")
            .With("0002.12.half-done.sql", "CREATE TABLE customer (id int PRIMARY KEY);\nSELECT * FROM missing_table;")
            .With("0003.13.create-order.sql", "CREATE TABLE purchase_order (id int PRIMARY KEY);");

        var code = Migrate(folder, out var output);

        code.ShouldBe(MigratorApp.MigrationFailed, output);
        output.ShouldContain("Migration failed on 0002.12.half-done.sql");
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var json = System.Text.Json.JsonDocument.Parse(line);
            json.RootElement.GetProperty("message").GetString()!.ShouldNotContain(" at ", customMessage: "no stack trace in the log");
        }

        Scalar("SELECT count(*) FROM information_schema.tables WHERE table_name IN ('customer', 'purchase_order')").ShouldBe(0L);
        Journal().ShouldBe(["0001.10.create-invoice.sql"]);
    }

    [Fact]
    public void Run_WhenAScriptHasDollarQuotedBodies_RunsItUnchanged()
    {
        using var folder = new ScriptFolder().With("0001.10.create-function.sql", """
            CREATE FUNCTION answer() RETURNS text LANGUAGE plpgsql AS $body$
            BEGIN
              RETURN '$name$';
            END;
            $body$;
            """);

        var code = Migrate(folder, out var output);

        code.ShouldBe(MigratorApp.Success, output);
        Scalar("SELECT answer()").ShouldBe("$name$");
    }

    public void Dispose()
    {
        if (_connectionString is not null)
        {
            DropDatabase.For.PostgresqlDatabase(_connectionString);
        }
    }

    private int Migrate(ScriptFolder folder, out string output)
    {
        Assert.SkipWhen(_connectionString is null, $"{ServerVariable} is not set: no local PostgreSQL to migrate.");
        var writer = new StringWriter();
        var environment = new Dictionary<string, string>
        {
            [MigratorOptions.ConnectionStringVariable] = _connectionString!,
            [MigratorOptions.ScriptsVariable] = folder.Path,
            [MigratorOptions.EnsureDatabaseVariable] = "true",
        };
        var code = MigratorApp.Run(environment.GetValueOrDefault, writer);
        output = writer.ToString();
        return code;
    }

    private object? Scalar(string sql)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var command = new NpgsqlCommand(sql, connection);
        return command.ExecuteScalar();
    }

    // The journal name is a contract with every existing database: written out here, never read from the code.
    private List<string> Journal()
    {
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var command = new NpgsqlCommand("SELECT scriptname FROM public.schema_versions ORDER BY schemaversionsid", connection);
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}
