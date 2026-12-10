namespace MarbleStudio.Migrator;

/// <summary>Settings read from the environment.</summary>
internal sealed record MigratorOptions(string ConnectionString, string ScriptsDirectory, bool EnsureDatabase)
{
    public const string ConnectionStringVariable = "MIGRATOR_CONNECTION_STRING";
    public const string ScriptsVariable = "MIGRATOR_SCRIPTS";
    public const string EnsureDatabaseVariable = "MIGRATOR_ENSURE_DATABASE";

    /// <summary>Reads the settings; returns null and the reasons when one is missing or invalid.</summary>
    public static MigratorOptions? FromEnvironment(Func<string, string?> get, out IReadOnlyList<string> errors)
    {
        var problems = new List<string>();
        var connectionString = get(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            problems.Add($"{ConnectionStringVariable} is not set.");
        }

        var scripts = get(ScriptsVariable);
        if (string.IsNullOrWhiteSpace(scripts))
        {
            problems.Add($"{ScriptsVariable} is not set (folder of the migration scripts).");
        }

        var ensure = false;
        var ensureValue = get(EnsureDatabaseVariable);
        if (!string.IsNullOrWhiteSpace(ensureValue) && !bool.TryParse(ensureValue, out ensure))
        {
            problems.Add($"{EnsureDatabaseVariable} must be true or false.");
        }

        errors = problems;
        return problems.Count == 0 ? new MigratorOptions(connectionString!, scripts!, ensure) : null;
    }
}
