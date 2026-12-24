using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using MarbleStudio.Hosting.Authentication;
using MarbleStudio.Hosting.Tests.Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace MarbleStudio.Hosting.Tests;

public sealed class ImpersonationTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Impersonating_GivesTheTargetUser_AndTheRealOneInImpersonatedBy()
    {
        await using var app = await StartLocalAsync();

        var me = await GetJsonAsync(app, "/api/me", impersonate: "alice");

        me.GetProperty("id").GetString().ShouldBe("alice");
        me.GetProperty("name").GetString().ShouldBe("Alice Martin");
        Strings(me, "roles").ShouldBe(["lecteur"]);
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Read]);
        var real = me.GetProperty("impersonatedBy");
        real.GetProperty("id").GetString().ShouldBe("dev");
        real.GetProperty("name").GetString().ShouldBe("Dev local");
        real.GetProperty("email").GetString().ShouldBe("dev@example.test");
    }

    [Fact]
    public async Task WithoutTheHeader_OrWithTheOwnId_TheUserStaysItself()
    {
        await using var app = await StartLocalAsync();

        var plain = await GetJsonAsync(app, "/api/me");
        var self = await GetJsonAsync(app, "/api/me", impersonate: "dev");

        foreach (var me in new[] { plain, self })
        {
            me.GetProperty("id").GetString().ShouldBe("dev");
            me.GetProperty("impersonatedBy").ValueKind.ShouldBe(JsonValueKind.Null);
        }
    }

    [Fact]
    public async Task Authorization_SeesTheEffectiveUser()
    {
        // The admin reads but does not write; the impersonated editor writes but does not read.
        await using var app = await StartLocalAsync();
        var client = app.GetTestClient();

        (await SendAsync(client, HttpMethod.Post, "/api/notes")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SendAsync(client, HttpMethod.Post, "/api/notes", "bob")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SendAsync(client, HttpMethod.Get, "/api/notes", "bob")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AnImpersonatedUser_NeverGetsThePermissionToImpersonate()
    {
        await using var app = await StartLocalAsync();

        var me = await GetJsonAsync(app, "/api/me", impersonate: "carole");

        Strings(me, "roles").ShouldBe(["admin"]);
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Read]);
        var search = await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/users", "carole");
        search.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("carole")]
    public async Task WithoutThePermission_Gives403Problem_EvenForATargetThatHasIt(string target)
    {
        await using var app = await StartLocalAsync("lecteur");

        var response = await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/me", target);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain(Impersonation.Permission);
    }

    [Fact]
    public async Task WithoutThePermission_TheOwnIdIsIgnored()
    {
        await using var app = await StartLocalAsync("lecteur");

        var me = await GetJsonAsync(app, "/api/me", impersonate: "dev");

        me.GetProperty("id").GetString().ShouldBe("dev");
        me.GetProperty("impersonatedBy").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task AnUnknownTarget_Gives400Problem()
    {
        await using var app = await StartLocalAsync();

        var response = await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/me", "nobody");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task AnAnonymousRequest_IgnoresTheHeader()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        var client = app.GetTestClient();

        (await SendAsync(client, HttpMethod.Get, "/api/me", "alice")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var open = await SendAsync(client, HttpMethod.Get, "/api/public", "alice");
        (await open.Content.ReadAsStringAsync(Token)).ShouldBe("\"anonymous\"");
    }

    [Fact]
    public async Task OutsideTheLocalMode_WithoutADirectory_Gives501Problem()
    {
        await using var app = await StartAsync(ForwardAuthSettings());
        var client = app.GetTestClient();

        var impersonating = await SendAsync(client, HttpMethod.Get, "/api/me", "alice", ForwardAuthAdmin);
        var searching = await SendAsync(client, HttpMethod.Get, "/api/users", headers: ForwardAuthAdmin);

        impersonating.StatusCode.ShouldBe(HttpStatusCode.NotImplemented);
        searching.StatusCode.ShouldBe(HttpStatusCode.NotImplemented);
        searching.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task OutsideTheLocalMode_UsesTheDirectoryOfTheApp()
    {
        await using var app = await StartAsync(
            ForwardAuthSettings(),
            configure: builder => builder.Services.AddSingleton<IUserDirectory>(new FixedDirectory(new DirectoryUser("u-9", "Zoé", null, ["editeur"]))));
        var client = app.GetTestClient();

        var response = await SendAsync(client, HttpMethod.Get, "/api/me", "u-9", ForwardAuthAdmin);
        var me = JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        me.GetProperty("id").GetString().ShouldBe("u-9");
        Strings(me, "permissions").ShouldBe([SecuredEndpoints.Write]);
        me.GetProperty("impersonatedBy").GetProperty("id").GetString().ShouldBe("u-1");
    }

    [Fact]
    public async Task TheDirectorySearch_MatchesIdNameOrEmail_SortedByName_AndBounded()
    {
        await using var app = await StartLocalAsync();

        var byName = await GetJsonAsync(app, "/api/users?search=MART");
        var byEmail = await GetJsonAsync(app, "/api/users?search=bob@");
        var all = await GetJsonAsync(app, "/api/users");
        var limited = await GetJsonAsync(app, "/api/users?limit=0");

        Ids(byName).ShouldBe(["alice"]);
        Ids(byEmail).ShouldBe(["bob"]);
        Ids(all).ShouldBe(["alice", "bob", "carole"]);
        Ids(limited).ShouldBe(["alice"]);
    }

    [Fact]
    public async Task TheDirectorySearch_RequiresThePermission()
    {
        await using var app = await StartLocalAsync("lecteur");

        var response = await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/users");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task TheDirectorySearch_WithoutARoleGrantingThePermission_RefusesToStart()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            "Local",
            configure: null,
            options => options.UseAuthentication(roles => roles.Role("lecteur", SecuredEndpoints.Read).Role("editeur", SecuredEndpoints.Write)),
            LocalSettings("lecteur"),
            MapDirectory));

        failure.Message.ShouldContain(Impersonation.Permission);
    }

    [Fact]
    public async Task OpenApi_DeclaresTheRefusalsOfTheDirectorySearch()
    {
        await using var app = await StartAsync(ForwardAuthSettings(), "Development");

        var document = JsonElement.Parse(await app.GetTestClient().GetStringAsync("/openapi/v1.json", Token));
        var operation = document.GetProperty("paths").GetProperty("/api/users").GetProperty("get");
        var codes = operation.GetProperty("responses").EnumerateObject().Select(response => response.Name).Order(StringComparer.Ordinal);

        codes.ShouldBe(["200", "401", "403", "501"]);
        operation.GetProperty("operationId").GetString().ShouldBe("SearchUsers");
    }

    [Fact]
    public async Task EveryImpersonatedRequest_IsLoggedAndTracedWithBothUsers()
    {
        var logs = new CapturingLoggerProvider();
        var activities = new ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            // Kept at its start: the test host stops it after the response, maybe after the assertions.
            ActivityStarted = activities.Enqueue,
        };
        ActivitySource.AddActivityListener(listener);
        await using var app = await StartLocalAsync(configure: builder => CaptureLogs(builder, logs));

        await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/notes", "alice");

        var entry = logs.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldBe("User dev acts as alice: GET /api/notes");
        entry.Scopes.ShouldContain(scope => Equals(scope.GetValueOrDefault("UserId"), "alice") && Equals(scope.GetValueOrDefault("RealUserId"), "dev"));
        activities.ShouldContain(activity =>
            (string?)activity.GetTagItem("enduser.id") == "alice" && (string?)activity.GetTagItem("marblestudio.real_user.id") == "dev");
    }

    [Fact]
    public async Task ARefusedImpersonation_IsLoggedAsAWarning()
    {
        var logs = new CapturingLoggerProvider();
        await using var app = await StartLocalAsync("lecteur", builder => CaptureLogs(builder, logs));

        await SendAsync(app.GetTestClient(), HttpMethod.Get, "/api/notes", "alice");

        var entry = logs.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldBe("User dev tried to act as alice without the permission");
    }

    private static void CaptureLogs(WebApplicationBuilder builder, CapturingLoggerProvider logs)
    {
        builder.Logging.AddProvider(logs);
        builder.Logging.AddFilter<CapturingLoggerProvider>(typeof(ImpersonationMiddleware).FullName, LogLevel.Information);
    }

    [Theory]
    [InlineData(null, "every user needs an Id")]
    [InlineData("alice", "the Id alice is given twice")]
    public async Task AnInvalidLocalDirectory_RefusesToStart(string? secondId, string expected)
    {
        var settings = LocalSettings("admin");
        settings["MarbleStudio:Auth:LocalDirectory:0:Id"] = "alice";
        settings["MarbleStudio:Auth:LocalDirectory:1:Name"] = "Sans identifiant";
        settings["MarbleStudio:Auth:LocalDirectory:1:Id"] = secondId;

        var failure = await Should.ThrowAsync<OptionsValidationException>(() => StartAsync(settings, "Local"));

        failure.Message.ShouldContain(expected);
    }

    private static readonly Dictionary<string, string> ForwardAuthAdmin = new()
    {
        [ForwardAuthHandler.UserHeader] = "u-1",
        [ForwardAuthHandler.GroupsHeader] = "notes-admin",
    };

    private static Task<WebApplication> StartLocalAsync(string role = "admin", Action<WebApplicationBuilder>? configure = null)
    {
        var settings = LocalSettings(role);
        AddDirectoryUser(settings, 0, "bob", "Bob Durand", "bob@example.test", "editeur");
        AddDirectoryUser(settings, 1, "alice", "Alice Martin", "alice@example.test", "lecteur");
        AddDirectoryUser(settings, 2, "carole", "Carole Petit", null, "admin");
        return StartAsync(settings, "Local", configure);
    }

    private static Task<WebApplication> StartAsync(IDictionary<string, string?> settings, string environment = "Production", Action<WebApplicationBuilder>? configure = null) =>
        TestApp.StartAsync(environment, configure, Roles, settings, MapDirectory);

    private static void Roles(MarbleStudioOptions options) => options.UseAuthentication(roles => roles
        .Role("lecteur", SecuredEndpoints.Read)
        .Role("editeur", SecuredEndpoints.Write)
        .Role("admin", SecuredEndpoints.Read, Impersonation.Permission));

    private static void MapDirectory(WebApplication app) => app.MapGroup("/api").MapUserDirectory();

    private static Dictionary<string, string?> LocalSettings(string role) => new()
    {
        ["MarbleStudio:Auth:Mode"] = "Local",
        ["MarbleStudio:Auth:Application"] = "notes",
        ["MarbleStudio:Auth:LocalUser:Id"] = "dev",
        ["MarbleStudio:Auth:LocalUser:Name"] = "Dev local",
        ["MarbleStudio:Auth:LocalUser:Email"] = "dev@example.test",
        ["MarbleStudio:Auth:LocalUser:Roles:0"] = role,
    };

    private static void AddDirectoryUser(Dictionary<string, string?> settings, int index, string id, string name, string? email, string role)
    {
        var prefix = $"MarbleStudio:Auth:LocalDirectory:{index}";
        settings[$"{prefix}:Id"] = id;
        settings[$"{prefix}:Name"] = name;
        settings[$"{prefix}:Email"] = email;
        settings[$"{prefix}:Roles:0"] = role;
    }

    private static Dictionary<string, string?> ForwardAuthSettings() => new()
    {
        ["MarbleStudio:Auth:Mode"] = "ForwardAuth",
        ["MarbleStudio:Auth:Application"] = "notes",
    };

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? impersonate = null,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (impersonate is not null)
        {
            request.Headers.Add(Impersonation.Header, impersonate);
        }
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            request.Headers.Add(name, value);
        }
        return await client.SendAsync(request, Token);
    }

    private static async Task<JsonElement> GetJsonAsync(WebApplication app, string path, string? impersonate = null)
    {
        var response = await SendAsync(app.GetTestClient(), HttpMethod.Get, path, impersonate);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));
    }

    private static string?[] Strings(JsonElement element, string property) =>
        [.. element.GetProperty(property).EnumerateArray().Select(item => item.GetString())];

    private static string?[] Ids(JsonElement users) =>
        [.. users.EnumerateArray().Select(user => user.GetProperty("id").GetString())];

    private sealed class FixedDirectory(DirectoryUser user) : IUserDirectory
    {
        public Task<DirectoryUser?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult(id == user.Id ? user : null);

        public Task<IReadOnlyList<UserSummary>> SearchAsync(string? search, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserSummary>>([new UserSummary(user.Id, user.Name ?? user.Id, user.Email)]);
    }

    private sealed record LogEntry(LogLevel Level, string Message, IReadOnlyList<IReadOnlyDictionary<string, object?>> Scopes);

    /// <summary>
    /// Keeps every entry of the impersonation middleware with the scopes active when it was written. Other
    /// categories are dropped: the host writes its own warnings, which differ between systems.
    /// </summary>
    private sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

        public ConcurrentQueue<LogEntry> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            categoryName == typeof(ImpersonationMiddleware).FullName ? new CapturingLogger(this) : NullLogger.Instance;

        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(CapturingLoggerProvider provider) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => provider._scopes.Push(state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                List<IReadOnlyDictionary<string, object?>> scopes = [];
                provider._scopes.ForEachScope(
                    (scope, list) =>
                    {
                        if (scope is IEnumerable<KeyValuePair<string, object>> pairs)
                        {
                            list.Add(pairs.ToDictionary(pair => pair.Key, pair => (object?)pair.Value, StringComparer.Ordinal));
                        }
                    },
                    scopes);
                provider.Entries.Enqueue(new LogEntry(logLevel, formatter(state, exception), scopes));
            }
        }
    }
}
