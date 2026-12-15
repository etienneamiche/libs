namespace MarbleStudio.Hosting.Authentication;

/// <summary>How the app learns who the user is (<c>MarbleStudio:Auth:Mode</c>).</summary>
public enum AuthenticationMode
{
    /// <summary>A bearer token issued by Authentik, validated with its public keys.</summary>
    Oidc,

    /// <summary>The identity headers set by Authentik through the Traefik forward-auth middleware.</summary>
    ForwardAuth,

    /// <summary>A fictitious user read from the configuration, accepted only in the <c>Local</c> environment.</summary>
    Local,
}
