using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// Reads the identity headers set by Authelia through Traefik. They can be trusted only because a
/// NetworkPolicy lets nothing but Traefik reach the app, and because Traefik replaces the four of them in each request.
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
    // The account name, which is also the id: Authelia sends no other stable identifier.
    public const string UserHeader = "Remote-User";
    public const string NameHeader = "Remote-Name";
    public const string EmailHeader = "Remote-Email";
    public const string GroupsHeader = "Remote-Groups";

    private static readonly string[] IdentityHeaders = [UserHeader, NameHeader, EmailHeader, GroupsHeader];

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var headers = Request.Headers;
        // Authelia sends each header once. Two values would be joined by a comma, the separator of the groups.
        if (IdentityHeaders.Any(header => headers[header].Count > 1))
        {
            return Task.FromResult(AuthenticateResult.Fail("An identity header was sent twice."));
        }

        var id = headers[UserHeader].ToString();
        if (string.IsNullOrWhiteSpace(id))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var groups = headers[GroupsHeader].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var principal = UserPrincipal.Create(SchemeName, id, headers[NameHeader].ToString(), headers[EmailHeader].ToString(), groups, settings.Value, rolePermissions);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
