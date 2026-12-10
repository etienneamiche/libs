using System.Text.Json.Serialization;

namespace MarbleStudio.Migrator;

/// <summary>One line of the migrator's log.</summary>
internal sealed record LogLine(
    [property: JsonPropertyName("level")] string Level,
    [property: JsonPropertyName("message")] string Message);

[JsonSerializable(typeof(LogLine))]
internal sealed partial class LogLineContext : JsonSerializerContext;
