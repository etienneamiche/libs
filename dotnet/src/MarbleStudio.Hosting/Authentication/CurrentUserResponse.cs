namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// The current user as the front reads it (<c>GET /me</c> under the API group of the app, <c>/api/me</c> by
/// convention): the effective user, with sorted roles and permissions, and <paramref name="ImpersonatedBy"/>,
/// the signed-in user while it impersonates the effective one, null otherwise.
/// </summary>
public sealed record CurrentUserResponse(
    string Id,
    string Name,
    string? Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    UserSummary? ImpersonatedBy);
