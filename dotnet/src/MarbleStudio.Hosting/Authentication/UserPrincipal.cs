using System.Security.Claims;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Builds the principal of every mode the same way: identity, roles from the groups, then permissions.</summary>
internal static class UserPrincipal
{
    public const string IdClaim = "sub";
    public const string NameClaim = "name";
    public const string EmailClaim = "email";
    public const string RoleClaim = "role";
    public const string PermissionClaim = "permission";

    public static ClaimsPrincipal Create(
        string scheme,
        string id,
        string? name,
        string? email,
        IEnumerable<string> groups,
        AuthSettings settings,
        RolePermissions rolePermissions)
    {
        var roles = groups
            .Where(group => group.Length > settings.GroupPrefix.Length && group.StartsWith(settings.GroupPrefix, StringComparison.Ordinal))
            .Select(group => group[settings.GroupPrefix.Length..])
            .Distinct(StringComparer.Ordinal)
            .ToList();

        List<Claim> claims = [new(IdClaim, id), new(NameClaim, string.IsNullOrWhiteSpace(name) ? id : name)];
        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(EmailClaim, email));
        }
        claims.AddRange(roles.Select(role => new Claim(RoleClaim, role)));
        claims.AddRange(rolePermissions.PermissionsOf(roles).Select(permission => new Claim(PermissionClaim, permission)));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, NameClaim, RoleClaim));
    }
}
