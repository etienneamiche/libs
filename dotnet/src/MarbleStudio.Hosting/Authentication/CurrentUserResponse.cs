namespace MarbleStudio.Hosting.Authentication;

/// <summary>The current user as the front reads it (<c>GET /me</c> under the API group of the app, <c>/api/me</c> by convention). Roles and permissions are sorted.</summary>
public sealed record CurrentUserResponse(string Id, string Name, string? Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);
