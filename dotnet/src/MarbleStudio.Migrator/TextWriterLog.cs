using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using DbUp.Engine.Output;

namespace MarbleStudio.Migrator;

/// <summary>
/// Log written as one JSON object per line ({"level", "message"}), like the apps' logs. An exception is reduced to
/// its message: DbUp passes the whole stack trace as an argument, which is not repeated.
/// </summary>
internal sealed class TextWriterLog(TextWriter output) : IUpgradeLog
{
    // Relaxed escaping keeps < > ' readable in the messages (a log line, never HTML).
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = LogLineContext.Default,
    };

    public void LogTrace(string format, params object[] args) { }

    public void LogDebug(string format, params object[] args) { }

    public void LogInformation(string format, params object[] args) => Write("info", Format(format, args));

    public void LogWarning(string format, params object[] args) => Write("warning", Format(format, args));

    public void LogError(string format, params object[] args) => Write("error", Format(format, args));

    public void LogError(Exception ex, string format, params object[] args) => Write("error", ex.Message);

    /// <summary>Writes one log line.</summary>
    public void Write(string level, string message) =>
        output.WriteLine(JsonSerializer.Serialize(new LogLine(level, message), JsonOptions));

    private static string Format(string format, object[] args) =>
        args.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, args);
}
