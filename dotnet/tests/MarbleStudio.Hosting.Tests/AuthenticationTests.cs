using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using MarbleStudio.Hosting.Authentication;
using MarbleStudio.Hosting.Tests.Fixtures;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Shouldly;

namespace MarbleStudio.Hosting.Tests;

public sealed class AuthenticationTests
{
    private const string Issuer = "https://auth.example.test";
    private const string Audience = "notes-client";

    private static readonly string[] TokenGroups = ["notes-editeur", "autre-admin"];

    private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "test-key" };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Local_GivesTheConfiguredUserWithSortedRolesAndPermissions()
    {
        await using var app = await StartAsync(LocalSettings("editeur", "lecteur"), "Local");

        var me = await GetJsonAsync(app.GetTestClient(), "/api/me");

        me.GetProperty("id").GetString().ShouldBe("dev");
        me.GetProperty("name").GetString().ShouldBe("Dev local");
        me.GetProperty("email").GetString().ShouldBe("dev@example.test");
        Strings(me, "roles").ShouldBe(["editeur", "lecteur"]);
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Read, SecuredEndpoints.Write]);
    }

    [Fact]
    public async Task Local_OutsideTheLocalEnvironment_RefusesToStart()
    {
        var failure = await Should.ThrowAsync<OptionsValidationException>(() => StartAsync(LocalSettings("lecteur"), "Development"));

        failure.Message.ShouldContain("Local environment");
    }

    [Fact]
    public async Task Permission_WhenGrantedByARole_Passes_AndOtherwiseGives403Problem()
    {
        await using var app = await StartAsync(LocalSettings("lecteur"), "Local");
        var client = app.GetTestClient();

        (await client.GetAsync("/api/notes", Token)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var refused = await client.PostAsync("/api/notes", content: null, Token);

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        refused.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task ForwardAuth_WithoutHeaders_Gives401Problem_ButKeepsProbesAndAnonymousRoutesOpen()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        var client = app.GetTestClient();

        var refused = await client.GetAsync("/api/me", Token);

        refused.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        refused.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await client.GetAsync(HostingApplicationExtensions.LivenessPath, Token)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetStringAsync("/api/public", Token)).ShouldBe("\"anonymous\"");
    }

    [Fact]
    public async Task ForwardAuth_ReadsTheAutheliaHeaders_AndKeepsOnlyTheGroupsOfTheApp()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        // The names and the format are a contract with Authelia: written out, not taken from the handler.
        request.Headers.Add("Remote-User", "alice");
        request.Headers.Add("Remote-Name", "Alice Martin");
        request.Headers.Add("Remote-Email", "alice@example.test");
        request.Headers.Add("Remote-Groups", "notes-lecteur,factures-admin,notes-,admins");

        var response = await app.GetTestClient().SendAsync(request, Token);
        var me = JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        me.GetProperty("id").GetString().ShouldBe("alice");
        me.GetProperty("name").GetString().ShouldBe("Alice Martin");
        me.GetProperty("email").GetString().ShouldBe("alice@example.test");
        Strings(me, "roles").ShouldBe(["lecteur"]);
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Read]);
    }

    [Fact]
    public async Task ForwardAuth_WithTheAccountNameOnly_UsesItAsTheName_AndGivesNoRole()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add("Remote-User", "alice");
        request.Headers.Add("Remote-Name", "");
        request.Headers.Add("Remote-Groups", "");

        var response = await app.GetTestClient().SendAsync(request, Token);
        var me = JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        me.GetProperty("name").GetString().ShouldBe("alice");
        Strings(me, "roles").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Remote-User", "bob")]
    [InlineData("Remote-Groups", "notes-admin")]
    public async Task ForwardAuth_WithAHeaderSentTwice_Gives401(string header, string second)
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add("Remote-User", "alice");
        request.Headers.Add("Remote-Groups", "notes-lecteur");
        request.Headers.Add(header, second);

        var response = await app.GetTestClient().SendAsync(request, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ForwardAuth_IgnoresTheHeadersThatTraefikDoesNotReplace()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add("X-authentik-uid", "alice");
        request.Headers.Add("X-authentik-groups", "notes-lecteur");
        request.Headers.Add("Remote_User", "alice");

        var response = await app.GetTestClient().SendAsync(request, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Oidc_WithAValidToken_GivesTheUserOfTheToken()
    {
        await using var app = await StartOidcAsync();
        var client = BearerClient(app, CreateToken(DateTime.UtcNow.AddMinutes(5)));

        var me = await GetJsonAsync(client, "/api/me");

        me.GetProperty("id").GetString().ShouldBe("u-7");
        me.GetProperty("name").GetString().ShouldBe("Bob");
        Strings(me, "roles").ShouldBe(["editeur"]);
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Write]);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("audience")]
    [InlineData("issuer")]
    [InlineData("key")]
    [InlineData("none")]
    public async Task Oidc_WithAnInvalidOrMissingToken_Gives401(string flaw)
    {
        await using var app = await StartOidcAsync();
        var token = flaw switch
        {
            "expired" => CreateToken(DateTime.UtcNow.AddMinutes(-10)),
            "audience" => CreateToken(DateTime.UtcNow.AddMinutes(5), audience: "other-client"),
            "issuer" => CreateToken(DateTime.UtcNow.AddMinutes(5), issuer: "https://elsewhere.test/"),
            "key" => CreateToken(DateTime.UtcNow.AddMinutes(5), key: new RsaSecurityKey(RSA.Create(2048)) { KeyId = "test-key" }),
            _ => null,
        };

        var response = await BearerClient(app, token).GetAsync("/api/me", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Oidc_WithAValidTokenWithoutSubject_Gives401()
    {
        await using var app = await StartOidcAsync();

        var response = await BearerClient(app, CreateToken(DateTime.UtcNow.AddMinutes(5), subject: null)).GetAsync("/api/me", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/ready")]
    [InlineData("/openapi/v1.json")]
    public async Task ProbesAndOpenApi_StayAnonymous_WhenAuthenticationIsOn(string path)
    {
        await using var app = await StartAsync(ForwardAuthSettings(), "Development");

        var response = await app.GetTestClient().GetAsync(path, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/api/notes", true)]
    [InlineData("/api/me", false)]
    [InlineData("/api/profile", false)]
    public async Task OpenApi_DeclaresThe401OfProtectedRoutes_AndThe403OfAPermission(string path, bool forbidden)
    {
        await using var app = await StartAsync(ForwardAuthSettings(), "Development");

        var document = JsonElement.Parse(await app.GetTestClient().GetStringAsync("/openapi/v1.json", Token));
        var responses = document.GetProperty("paths").GetProperty(path).GetProperty("get").GetProperty("responses");

        responses.TryGetProperty("401", out _).ShouldBeTrue();
        responses.TryGetProperty("403", out _).ShouldBe(forbidden);
    }

    [Fact]
    public async Task APermissionGrantedByNoRole_RefusesToStart()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            "Production",
            configure: null,
            Roles,
            ForwardAuthSettings(),
            map: app => app.MapGet("/api/typo", () => "x").RequirePermission("Notes.Raed")));

        failure.Message.ShouldContain("Notes.Raed");
    }

    [Theory]
    [InlineData(null, "notes", "http://auth.test/", Audience, "Mode is required")]
    [InlineData("ForwardAuth", null, null, null, "Application is required")]
    [InlineData("ForwardAuth", "Notes", null, null, "Application must be lowercase")]
    [InlineData("Oidc", "notes", "http://auth.test/", Audience, "Authority must be an https URL")]
    [InlineData("Oidc", "notes", Issuer, "", "Audience is required")]
    [InlineData("Local", "notes", null, null, "LocalUser:Id is required")]
    public async Task MissingOrUnsafeSettings_RefuseToStart(string? mode, string? application, string? authority, string? audience, string expected)
    {
        var settings = new Dictionary<string, string?>
        {
            ["MarbleStudio:Auth:Mode"] = mode,
            ["MarbleStudio:Auth:Application"] = application,
            ["MarbleStudio:Auth:Authority"] = authority,
            ["MarbleStudio:Auth:Audience"] = audience,
        };

        var failure = await Should.ThrowAsync<OptionsValidationException>(() => StartAsync(settings));

        failure.Message.ShouldContain(expected);
    }

    [Fact]
    public void RolePermissions_MergesARoleDeclaredTwice()
    {
        var roles = new RolePermissions().Role("admin", "A").Role("admin", "B", "A").Role("lecteur", "C");

        roles.PermissionsOf(["admin"]).Order(StringComparer.Ordinal).ShouldBe(["A", "B"]);
        roles.PermissionsOf(["inconnu"]).ShouldBeEmpty();
        roles.AllPermissions.Order(StringComparer.Ordinal).ShouldBe(["A", "B", "C"]);
    }

    private static Task<WebApplication> StartAsync(IDictionary<string, string?> settings, string environment = "Production", Action<WebApplicationBuilder>? configure = null) =>
        TestApp.StartAsync(environment, configure, Roles, settings);

    private static void Roles(MarbleStudioOptions options) => options.UseAuthentication(roles => roles
        .Role("lecteur", SecuredEndpoints.Read)
        .Role("editeur", SecuredEndpoints.Write));

    private static Task<WebApplication> StartOidcAsync() => StartAsync(
        new Dictionary<string, string?>
        {
            ["MarbleStudio:Auth:Mode"] = "Oidc",
            ["MarbleStudio:Auth:Application"] = "notes",
            ["MarbleStudio:Auth:Authority"] = Issuer,
            ["MarbleStudio:Auth:Audience"] = Audience,
        },
        configure: builder => builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, jwt =>
        {
            // The discovery document of Authelia, without the network.
            var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            configuration.SigningKeys.Add(SigningKey);
            jwt.Configuration = configuration;
        }));

    private static Dictionary<string, string?> LocalSettings(params string[] roles)
    {
        var settings = new Dictionary<string, string?>
        {
            ["MarbleStudio:Auth:Mode"] = "Local",
            ["MarbleStudio:Auth:Application"] = "notes",
            ["MarbleStudio:Auth:LocalUser:Id"] = "dev",
            ["MarbleStudio:Auth:LocalUser:Name"] = "Dev local",
            ["MarbleStudio:Auth:LocalUser:Email"] = "dev@example.test",
        };
        for (var i = 0; i < roles.Length; i++)
        {
            settings[$"MarbleStudio:Auth:LocalUser:Roles:{i}"] = roles[i];
        }
        return settings;
    }

    private static Dictionary<string, string?> ForwardAuthSettings() => new()
    {
        ["MarbleStudio:Auth:Mode"] = "ForwardAuth",
        ["MarbleStudio:Auth:Application"] = "notes",
    };

    private static string CreateToken(DateTime expires, string audience = Audience, string issuer = Issuer, SecurityKey? key = null, string? subject = "u-7")
    {
        var claims = new Dictionary<string, object> { ["name"] = "Bob", ["groups"] = TokenGroups };
        if (subject is not null)
        {
            claims["sub"] = subject;
        }
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = expires.AddMinutes(-30),
            NotBefore = expires.AddMinutes(-30),
            Expires = expires,
            Claims = claims,
            SigningCredentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.RsaSha256),
        });
    }

    private static HttpClient BearerClient(WebApplication app, string? token)
    {
        var client = app.GetTestClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return client;
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path, Token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));
    }

    private static string?[] Strings(JsonElement element, string property) =>
        [.. element.GetProperty(property).EnumerateArray().Select(item => item.GetString())];
}
