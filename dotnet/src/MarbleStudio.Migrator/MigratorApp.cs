using DbUp;
using DbUp.Engine;

namespace MarbleStudio.Migrator;

/// <summary>Applies the migration scripts of a folder to a PostgreSQL database.</summary>
internal static class MigratorApp
{
    public const int Success = 0;
    public const int MigrationFailed = 1;
    public const int InvalidInput = 2;

    /// <summary>Schema and table of the journal of applied scripts.</summary>
    public const string JournalSchema = "public";
    public const string JournalTable = "schema_versions";

    /// <summary>Runs the migration; never writes the connection string.</summary>
    public static int Run(Func<string, string?> environment, TextWriter output)
    {
        var log = new TextWriterLog(output);
        var options = MigratorOptions.FromEnvironment(environment, out var optionErrors);
        if (options is null)
        {
            return Fail(log, optionErrors);
        }

        var scripts = ScriptCatalog.Load(options.ScriptsDirectory, out var scriptErrors);
        if (scriptErrors.Count > 0)
        {
            return Fail(log, scriptErrors);
        }

        log.Write("info", $"{scripts.Count} script(s) in {options.ScriptsDirectory}.");
        try
        {
            if (options.EnsureDatabase)
            {
                EnsureDatabase.For.PostgresqlDatabase(options.ConnectionString, log);
            }

            // One transaction per script: a failing script is not half applied. Variables are disabled so that
            // $name$ in a script (dollar-quoted bodies) is never replaced.
            var upgrader = DeployChanges.To
                .PostgresqlDatabase(options.ConnectionString)
                .WithScripts(scripts.Select(s => new SqlScript(s.Name, s.Contents)))
                .WithTransactionPerScript()
                .WithVariablesDisabled()
                .JournalToPostgresqlTable(JournalSchema, JournalTable)
                .LogTo(log)
                .Build();

            var result = upgrader.PerformUpgrade();
            if (!result.Successful)
            {
                log.Write("error", result.ErrorScript is null ? "Migration failed." : $"Migration failed on {result.ErrorScript.Name}.");
                return MigrationFailed;
            }
        }
#pragma warning disable CA1031 // Any failure (connection, database creation) ends the run with a non-zero exit code.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            log.Write("error", $"Migration failed: {ex.Message}");
            return MigrationFailed;
        }

        log.Write("info", "Database up to date.");
        return Success;
    }

    private static int Fail(TextWriterLog log, IEnumerable<string> errors)
    {
        foreach (var error in errors)
        {
            log.Write("error", error);
        }

        return InvalidInput;
    }
}
