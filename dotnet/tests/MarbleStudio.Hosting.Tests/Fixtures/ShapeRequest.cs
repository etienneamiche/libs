using System.Text.Json.Serialization;

namespace MarbleStudio.Hosting.Tests.Fixtures;

[JsonPolymorphic]
[JsonDerivedType(typeof(ShapeRequest), "shape")]
[JsonDerivedType(typeof(CircleRequest), "circle")]
public record ShapeRequest
{
    public string Name { get; init; } = "";
}
