using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Reads the principal built by <see cref="UserPrincipal"/>.</summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("ICurrentUser is only available during a request.");

    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;

    public string Id => Required(UserPrincipal.IdClaim);

    public string Name => Required(UserPrincipal.NameClaim);

    public string? Email => Principal.FindFirstValue(UserPrincipal.EmailClaim);

    public IReadOnlySet<string> Roles => Values(UserPrincipal.RoleClaim);

    public IReadOnlySet<string> Permissions => Values(UserPrincipal.PermissionClaim);

    public bool HasPermission(string permission) => Principal.HasClaim(UserPrincipal.PermissionClaim, permission);

    public bool IsImpersonated => IsAuthenticated && Principal.HasClaim(claim => claim.Type == UserPrincipal.RealIdClaim);

    public UserSummary RealUser => IsImpersonated
        ? new UserSummary(Required(UserPrincipal.RealIdClaim), Required(UserPrincipal.RealNameClaim), Principal.FindFirstValue(UserPrincipal.RealEmailClaim))
        : new UserSummary(Id, Name, Email);

    private string Required(string type) =>
        IsAuthenticated && Principal.FindFirstValue(type) is { } value
            ? value
            : throw new InvalidOperationException("The request is anonymous: check ICurrentUser.IsAuthenticated first.");

    private HashSet<string> Values(string type) =>
        Principal.FindAll(type).Select(claim => claim.Value).ToHashSet(StringComparer.Ordinal);
}
