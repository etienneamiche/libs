using System.Globalization;
using DbUp.Engine.Output;

namespace MarbleStudio.Migrator;

/// <summary>DbUp log written to a text writer (standard output in the container).</summary>
internal sealed class TextWriterLog(TextWriter output) : IUpgradeLog
{
    public void LogTrace(string format, params object[] args) { }

    public void LogDebug(string format, params object[] args) { }

    public void LogInformation(string format, params object[] args) => Write("info", format, args);

    public void LogWarning(string format, params object[] args) => Write("warning", format, args);

    public void LogError(string format, params object[] args) => Write("error", format, args);

    public void LogError(Exception ex, string format, params object[] args)
    {
        Write("error", format, args);
        output.WriteLine($"error: {ex.Message}");
    }

    private void Write(string level, string format, object[] args) =>
        output.WriteLine($"{level}: {(args.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, args))}");
}
