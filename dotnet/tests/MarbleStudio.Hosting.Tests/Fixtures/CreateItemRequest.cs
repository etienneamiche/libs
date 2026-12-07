namespace MarbleStudio.Hosting.Tests.Fixtures;

public sealed record CreateItemRequest
{
    public required string Name { get; init; }

    public int Quantity { get; init; }
}
