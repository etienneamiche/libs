using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Authenticates every request as the fictitious user of the configuration (Local environment only).</summary>
internal sealed class LocalUserHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<AuthSettings> settings,
    RolePermissions rolePermissions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "MarbleStudio.Local";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var current = settings.Value;
        var user = current.LocalUser;
        var groups = user.Roles.Select(role => current.GroupPrefix + role);
        var principal = UserPrincipal.Create(SchemeName, user.Id!, user.Name, user.Email, groups, current, rolePermissions);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
