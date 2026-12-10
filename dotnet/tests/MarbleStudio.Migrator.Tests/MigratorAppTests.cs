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
        output.ToString().ShouldContain("error: MIGRATOR_CONNECTION_STRING is not set.");
        output.ToString().ShouldContain("error: MIGRATOR_SCRIPTS is not set");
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
        output.ToString().ShouldContain("error: create-invoice.sql: expected NNNN.<issue>.<slug>.sql");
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
