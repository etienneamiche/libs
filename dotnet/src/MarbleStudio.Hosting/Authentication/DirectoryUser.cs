namespace MarbleStudio.Hosting.Authentication;

/// <summary>A user of the directory, with its roles in this app, without the group prefix.</summary>
public sealed record DirectoryUser(string Id, string? Name, string? Email, IReadOnlyCollection<string> Roles);
