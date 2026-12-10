using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MarbleStudio.Migrator;

/// <summary>A migration script: its file name is its identity in the journal.</summary>
internal sealed record MigrationScript(int Number, string Name, string Contents);

/// <summary>Reads and checks the migration scripts of a folder, before any connection.</summary>
internal static partial class ScriptCatalog
{
    /// <summary>NNNN.&lt;issue&gt;.&lt;slug&gt;.sql, for example 0042.123.add-invoice-status.sql.</summary>
    [GeneratedRegex(@"\A(?<number>[0-9]{4})\.[0-9]+\.[a-z0-9]+(-[a-z0-9]+)*\.sql\z", RegexOptions.CultureInvariant)]
    private static partial Regex ScriptName();

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Loads the .sql files of the folder in number order; returns the reasons when one breaks the convention.</summary>
    public static IReadOnlyList<MigrationScript> Load(string directory, out IReadOnlyList<string> errors)
    {
        var problems = new List<string>();
        var scripts = new List<MigrationScript>();
        if (!Directory.Exists(directory))
        {
            errors = [$"Scripts folder not found: {directory}"];
            return [];
        }

        string[] paths;
        try
        {
            paths = Directory.GetFiles(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors = [$"Scripts folder not readable: {directory} ({ex.GetType().Name})."];
            return [];
        }

        foreach (var path in paths.Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (!name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var match = ScriptName().Match(name);
            if (!match.Success)
            {
                problems.Add($"{name}: expected NNNN.<issue>.<slug>.sql, for example 0042.123.add-invoice-status.sql.");
                continue;
            }

            string contents;
            try
            {
                contents = File.ReadAllText(path, StrictUtf8);
            }
            catch (DecoderFallbackException)
            {
                problems.Add($"{name}: not valid UTF-8.");
                continue;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{name}: not readable ({ex.GetType().Name}).");
                continue;
            }

            if (string.IsNullOrWhiteSpace(contents))
            {
                problems.Add($"{name}: empty script.");
                continue;
            }

            var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);
            scripts.Add(new MigrationScript(number, name, contents));
        }

        foreach (var duplicate in scripts.GroupBy(s => s.Number).Where(g => g.Count() > 1))
        {
            problems.Add($"Number {duplicate.Key:D4} used by several scripts: {string.Join(", ", duplicate.Select(s => s.Name))}.");
        }

        errors = problems;
        return problems.Count == 0 ? [.. scripts.OrderBy(s => s.Number)] : [];
    }
}
