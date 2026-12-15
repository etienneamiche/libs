namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// Acting as another user: a user with <see cref="Permission"/> sends <see cref="Header"/> with the id of the
/// user to act as. Grant the permission to a role of <see cref="MarbleStudioOptions.UseAuthentication"/>.
/// </summary>
public static class Impersonation
{
    /// <summary>The request header carrying the id of the user to act as.</summary>
    public const string Header = "X-Impersonate-User";

    /// <summary>The permission to impersonate, never granted to an impersonated user.</summary>
    public const string Permission = "Users.Impersonate";
}
