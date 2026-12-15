namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// The user of the current request: the only access to the identity in an app. Injected into handlers.
/// </summary>
public interface ICurrentUser
{
    /// <summary>False only on an endpoint that allows anonymous access.</summary>
    bool IsAuthenticated { get; }

    /// <summary>The stable identifier of the user. Throws when the request is anonymous.</summary>
    string Id { get; }

    /// <summary>The display name, the identifier when none is known. Throws when the request is anonymous.</summary>
    string Name { get; }

    /// <summary>The email address, when known.</summary>
    string? Email { get; }

    /// <summary>The roles of the user in this app, without the group prefix.</summary>
    IReadOnlySet<string> Roles { get; }

    /// <summary>The permissions granted by the roles.</summary>
    IReadOnlySet<string> Permissions { get; }

    /// <summary>True when one of the roles grants <paramref name="permission"/>.</summary>
    bool HasPermission(string permission);

    /// <summary>
    /// True when the signed-in user acts as another one (<see cref="Impersonation.Header"/>): the members above
    /// then describe the effective user, <see cref="RealUser"/> the signed-in one.
    /// </summary>
    bool IsImpersonated { get; }

    /// <summary>The signed-in user, the same as the effective one without impersonation. Throws when the request is anonymous.</summary>
    UserSummary RealUser { get; }
}
