namespace MarbleStudio.Hosting.Tests.Fixtures;

public sealed record CircleRequest : ShapeRequest
{
    public int Radius { get; init; }
}
