using Shouldly;

namespace MarbleStudio.Migrator.Tests;

/// <summary>Runs that stop before any connection: settings and scripts are checked first.</summary>
public sealed class MigratorAppTests
{
    private const string Secret = "Password=do-not-print";

    [Fact]
    public void Run_WhenSettingsAreMissing_ReturnsInvalidInputAndTheReasons()
    {
        var output = new StringWriter();

        var code = MigratorApp.Run(_ => null, output);

        code.ShouldBe(MigratorApp.InvalidInput);
        output.ToString().ShouldContain("""{"level":"error","message":"MIGRATOR_CONNECTION_STRING is not set."}""");
        output.ToString().ShouldContain("""{"level":"error","message":"MIGRATOR_SCRIPTS is not set""");
    }

    [Fact]
    public void Run_WhenEnsureDatabaseIsNotABoolean_ReturnsInvalidInput()
    {
        using var folder = new ScriptFolder();
        var output = new StringWriter();
        var environment = new Dictionary<string, string>
        {
            [MigratorOptions.ConnectionStringVariable] = $"Host=127.0.0.1;{Secret}",
            [MigratorOptions.ScriptsVariable] = folder.Path,
            [MigratorOptions.EnsureDatabaseVariable] = "yes",
        };

        var code = MigratorApp.Run(environment.GetValueOrDefault, output);

        code.ShouldBe(MigratorApp.InvalidInput);
        output.ToString().ShouldContain("MIGRATOR_ENSURE_DATABASE must be true or false.");
        output.ToString().ShouldNotContain(Secret);
    }

    [Theory]
    [InlineData("Host=127.0.0.1;Password=abc;def=ghi")]
    [InlineData("Host=127.0.0.1;Password=abc;Timeout=def-ghi")]
    [InlineData("Host=127.0.0.1;Password=abc;defghi=")]
    public void Run_WhenTheConnectionStringIsMalformed_ReturnsInvalidInputWithoutQuotingIt(string connectionString)
    {
        using var folder = new ScriptFolder().With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int);");
        var output = new StringWriter();
        var environment = new Dictionary<string, string>
        {
            [MigratorOptions.ConnectionStringVariable] = connectionString,
            [MigratorOptions.ScriptsVariable] = folder.Path,
        };

        var code = MigratorApp.Run(environment.GetValueOrDefault, output);

        code.ShouldBe(MigratorApp.InvalidInput);
        output.ToString().ShouldContain("MIGRATOR_CONNECTION_STRING is not a valid Npgsql connection string.");
        output.ToString().ShouldNotContain("def");
        output.ToString().ShouldNotContain("ghi");
        output.ToString().ShouldNotContain("abc");
    }

    [Fact]
    public void Run_WhenSettingsAreMissing_WritesOneJsonObjectPerLine()
    {
        var output = new StringWriter();

        MigratorApp.Run(_ => null, output);

        foreach (var line in output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var json = System.Text.Json.JsonDocument.Parse(line);
            json.RootElement.GetProperty("level").GetString().ShouldBe("error");
            json.RootElement.GetProperty("message").GetString().ShouldNotBeNullOrEmpty();
        }
    }

    [Fact]
    public void Run_WhenAScriptBreaksTheConvention_ReturnsInvalidInputWithoutConnecting()
    {
        using var folder = new ScriptFolder().With("create-invoice.sql", "CREATE TABLE invoice (id int);");
        var output = new StringWriter();
        var environment = new Dictionary<string, string>
        {
            // No server listens on port 1: reaching the database would fail with another message.
            [MigratorOptions.ConnectionStringVariable] = $"Host=127.0.0.1;Port=1;{Secret}",
            [MigratorOptions.ScriptsVariable] = folder.Path,
        };

        var code = MigratorApp.Run(environment.GetValueOrDefault, output);

        code.ShouldBe(MigratorApp.InvalidInput);
        output.ToString().ShouldContain("""{"level":"error","message":"create-invoice.sql: expected NNNN.<issue>.<slug>.sql""");
        output.ToString().ShouldNotContain(Secret);
    }

    [Fact]
    public void Run_WhenTheServerIsUnreachable_ReturnsMigrationFailedWithoutPrintingTheConnectionString()
    {
        using var folder = new ScriptFolder().With("0001.10.create-invoice.sql", "CREATE TABLE invoice (id int);");
        var output = new StringWriter();
        var environment = new Dictionary<string, string>
        {
            [MigratorOptions.ConnectionStringVariable] = $"Host=127.0.0.1;Port=1;Username=app;{Secret};Timeout=2",
            [MigratorOptions.ScriptsVariable] = folder.Path,
        };

        var code = MigratorApp.Run(environment.GetValueOrDefault, output);

        code.ShouldBe(MigratorApp.MigrationFailed);
        output.ToString().ShouldContain("Migration failed");
        output.ToString().ShouldNotContain(Secret);
    }
}
