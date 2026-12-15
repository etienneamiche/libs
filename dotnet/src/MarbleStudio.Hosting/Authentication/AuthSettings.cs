namespace MarbleStudio.Hosting.Authentication;

/// <summary>The <c>MarbleStudio:Auth</c> configuration section.</summary>
internal sealed class AuthSettings
{
    public const string SectionName = "MarbleStudio:Auth";

    public AuthenticationMode? Mode { get; set; }

    /// <summary>The app name: Authentik groups named <c>&lt;Application&gt;-&lt;role&gt;</c> give the roles.</summary>
    public string? Application { get; set; }

    /// <summary>Oidc: the Authentik issuer, whose discovery document gives the signing keys.</summary>
    public string? Authority { get; set; }

    /// <summary>Oidc: the expected audience, the client id of the app in Authentik.</summary>
    public string? Audience { get; set; }

    /// <summary>Oidc: the claim carrying the groups.</summary>
    public string GroupsClaim { get; set; } = "groups";

    /// <summary>Local: the fictitious user.</summary>
    public LocalUserSettings LocalUser { get; set; } = new();

    /// <summary>Local: the fictitious directory, the users an impersonation can target.</summary>
    public IList<LocalUserSettings> LocalDirectory { get; set; } = [];

    public string GroupPrefix => $"{Application}-";
}
