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
    public const string RealIdClaim = "real_sub";
    public const string RealNameClaim = "real_name";
    public const string RealEmailClaim = "real_email";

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
            .Select(group => group[settings.GroupPrefix.Length..]);
        return new ClaimsPrincipal(Identity(scheme, id, name, email, roles, rolePermissions));
    }

    /// <summary>
    /// The principal of <paramref name="target"/> acting for <paramref name="real"/>: the permissions of its
    /// roles, never the permission to impersonate, and the real user in the <c>real_*</c> claims.
    /// </summary>
    public static ClaimsPrincipal Impersonate(ClaimsPrincipal real, DirectoryUser target, RolePermissions rolePermissions)
    {
        var identity = Identity(real.Identity!.AuthenticationType!, target.Id, target.Name, target.Email, target.Roles, rolePermissions);
        foreach (var claim in identity.FindAll(claim => claim.Type == PermissionClaim && claim.Value == Impersonation.Permission).ToList())
        {
            identity.RemoveClaim(claim);
        }
        identity.AddClaim(new Claim(RealIdClaim, real.FindFirstValue(IdClaim)!));
        identity.AddClaim(new Claim(RealNameClaim, real.FindFirstValue(NameClaim)!));
        if (real.FindFirstValue(EmailClaim) is { } email)
        {
            identity.AddClaim(new Claim(RealEmailClaim, email));
        }
        return new ClaimsPrincipal(identity);
    }

    private static ClaimsIdentity Identity(string scheme, string id, string? name, string? email, IEnumerable<string> roleNames, RolePermissions rolePermissions)
    {
        var roles = roleNames.Distinct(StringComparer.Ordinal).ToList();
        List<Claim> claims = [new(IdClaim, id), new(NameClaim, string.IsNullOrWhiteSpace(name) ? id : name)];
        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(EmailClaim, email));
        }
        claims.AddRange(roles.Select(role => new Claim(RoleClaim, role)));
        claims.AddRange(rolePermissions.PermissionsOf(roles).Select(permission => new Claim(PermissionClaim, permission)));

        return new ClaimsIdentity(claims, scheme, NameClaim, RoleClaim);
    }
}
