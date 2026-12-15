using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// Reads the identity headers set by Authentik through Traefik. They can be trusted only because a
/// NetworkPolicy lets nothing but Traefik reach the app.
/// </summary>
internal sealed class ForwardAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<AuthSettings> settings,
    RolePermissions rolePermissions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "MarbleStudio.ForwardAuth";
    public const string UidHeader = "X-authentik-uid";
    public const string UsernameHeader = "X-authentik-username";
    public const string NameHeader = "X-authentik-name";
    public const string EmailHeader = "X-authentik-email";
    public const string GroupsHeader = "X-authentik-groups";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var headers = Request.Headers;
        var id = headers[UidHeader].ToString();
        if (string.IsNullOrWhiteSpace(id))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var name = headers[NameHeader].ToString() is { Length: > 0 } fullName ? fullName : headers[UsernameHeader].ToString();
        var groups = headers[GroupsHeader].ToString().Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var principal = UserPrincipal.Create(SchemeName, id, name, headers[EmailHeader].ToString(), groups, settings.Value, rolePermissions);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
