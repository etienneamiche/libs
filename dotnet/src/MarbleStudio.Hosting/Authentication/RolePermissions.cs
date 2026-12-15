namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// The permissions granted by each role of the app. Roles come from the Authentik groups
/// <c>&lt;app&gt;-&lt;role&gt;</c>; the code checks permissions, never roles.
/// </summary>
public sealed class RolePermissions
{
    private readonly Dictionary<string, HashSet<string>> _roles = new(StringComparer.Ordinal);

    /// <summary>Grants <paramref name="permissions"/> to <paramref name="role"/>. Can be called again for the same role.</summary>
    public RolePermissions Role(string role, params string[] permissions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        foreach (var permission in permissions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        }
        if (!_roles.TryGetValue(role, out var granted))
        {
            granted = new HashSet<string>(StringComparer.Ordinal);
            _roles[role] = granted;
        }
        granted.UnionWith(permissions);
        return this;
    }

    /// <summary>Every permission granted by at least one role: each one gets its policy.</summary>
    internal IEnumerable<string> AllPermissions => _roles.Values.SelectMany(permissions => permissions).Distinct(StringComparer.Ordinal);

    internal IEnumerable<string> PermissionsOf(IEnumerable<string> roles) =>
        roles.SelectMany(role => _roles.TryGetValue(role, out var granted) ? granted : []).Distinct(StringComparer.Ordinal);
}
