using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Registers the three modes behind one scheme that picks the configured one at the first request.</summary>
internal static class AuthenticationRegistration
{
    /// <summary>The default scheme: it forwards to the scheme of the configured mode.</summary>
    public const string SchemeName = "MarbleStudio";

    public static void AddMarbleStudioAuthentication(WebApplicationBuilder builder, RolePermissions rolePermissions)
    {
        var services = builder.Services;
        services.AddSingleton(rolePermissions);
        services.AddSingleton<IValidateOptions<AuthSettings>, AuthSettingsValidator>();
        services.AddOptions<AuthSettings>().BindConfiguration(AuthSettings.SectionName).ValidateOnStart();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<LocalUserDirectory>();
        services.AddSingleton<PermissionPolicyCheck.AppEndpoints>();
        services.AddHostedService<PermissionPolicyCheck>();

        // The configuration is read at the first request, not here: tests and hosts may still override it.
        services.AddAuthentication(SchemeName)
            .AddPolicyScheme(SchemeName, displayName: null, policy => policy.ForwardDefaultSelector = context =>
                SchemeOf(context.RequestServices.GetRequiredService<IOptions<AuthSettings>>().Value.Mode))
            .AddJwtBearer()
            .AddScheme<AuthenticationSchemeOptions, ForwardAuthHandler>(ForwardAuthHandler.SchemeName, displayName: null, configureOptions: null)
            .AddScheme<AuthenticationSchemeOptions, LocalUserHandler>(LocalUserHandler.SchemeName, displayName: null, configureOptions: null);

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthSettings>>((jwt, settings) => ConfigureJwtBearer(jwt, settings.Value, rolePermissions));

        var authorization = services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        foreach (var permission in rolePermissions.AllPermissions)
        {
            authorization.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireClaim(UserPrincipal.PermissionClaim, permission));
        }
    }

    private static string SchemeOf(AuthenticationMode? mode) => mode switch
    {
        AuthenticationMode.Oidc => JwtBearerDefaults.AuthenticationScheme,
        AuthenticationMode.ForwardAuth => ForwardAuthHandler.SchemeName,
        AuthenticationMode.Local => LocalUserHandler.SchemeName,
        _ => throw new InvalidOperationException($"{AuthSettings.SectionName}:Mode is not set."),
    };

    private static void ConfigureJwtBearer(JwtBearerOptions jwt, AuthSettings settings, RolePermissions rolePermissions)
    {
        if (settings.Mode != AuthenticationMode.Oidc)
        {
            return;
        }
        jwt.Authority = settings.Authority;
        jwt.Audience = settings.Audience;
        // Keep the claim names of the token (sub, email, groups) instead of the WS-Federation URIs.
        jwt.MapInboundClaims = false;
        jwt.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var token = context.Principal!;
                if (token.FindFirstValue(UserPrincipal.IdClaim) is not { Length: > 0 } id)
                {
                    context.Fail("The token has no sub claim.");
                    return Task.CompletedTask;
                }
                context.Principal = UserPrincipal.Create(
                    JwtBearerDefaults.AuthenticationScheme,
                    id,
                    token.FindFirstValue(UserPrincipal.NameClaim) ?? token.FindFirstValue("preferred_username"),
                    token.FindFirstValue(UserPrincipal.EmailClaim),
                    token.FindAll(settings.GroupsClaim).Select(claim => claim.Value),
                    settings,
                    rolePermissions);
                return Task.CompletedTask;
            },
        };
    }
}
