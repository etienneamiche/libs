namespace MarbleStudio.Hosting.Authentication;

/// <summary>A user as the front lists it: the directory search and the real user of an impersonation.</summary>
public sealed record UserSummary(string Id, string Name, string? Email);
