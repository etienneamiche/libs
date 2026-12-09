using System.Net;
using System.Text.Json;
using MarbleStudio.Hosting.Results;
using MarbleStudio.Hosting.Tests.Fixtures;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Shouldly;

namespace MarbleStudio.Hosting.Tests;

public sealed class HostingTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Liveness_WhenADependencyFails_StillReturnsHealthy()
    {
        await using var app = await TestApp.StartAsync(configure: AddFailingCheck);

        var response = await app.GetTestClient().GetAsync(HostingApplicationExtensions.LivenessPath, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Token)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Readiness_WhenADependencyFails_ReturnsServiceUnavailable()
    {
        await using var app = await TestApp.StartAsync(configure: AddFailingCheck);

        var response = await app.GetTestClient().GetAsync(HostingApplicationExtensions.ReadinessPath, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Readiness_WhenAllIsWell_ReturnsHealthy()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync(HostingApplicationExtensions.ReadinessPath, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnhandledException_ReturnsProblemDetailsWithoutInternalDetail()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync("/api/items/boom", Token);
        var body = await response.Content.ReadAsStringAsync(Token);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        body.ShouldNotContain("détail interne");
        body.ShouldNotContain("InvalidOperationException");
        JsonElement.Parse(body).GetProperty("traceId").GetString().ShouldBe(TraceIdOf(response));
    }

    [Fact]
    public async Task UnknownRoute_ReturnsProblemDetails()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync("/api/nothing", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task InvalidRequest_ReturnsValidationProblemPerField()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().PostAsJsonAsync("/api/items", new { name = "", quantity = 0 }, Token);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        errors.TryGetProperty("Name", out _).ShouldBeTrue();
        errors.TryGetProperty("Quantity", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ValidationProblem_CarriesTheSameTraceIdAsTheHeader()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().PostAsJsonAsync("/api/items", new { name = "", quantity = 0 }, Token);

        (await ReadJsonAsync(response)).GetProperty("traceId").GetString().ShouldBe(TraceIdOf(response));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task OnlyOneOfTwoArgumentsInvalid_ReturnsValidationProblem(int fromQuery, int fromBody)
    {
        await using var app = await TestApp.StartAsync();

        // The first argument comes from the query ([AsParameters]), the second from the body.
        var response = await app.GetTestClient().PostAsJsonAsync($"/api/items/pair?quantity={fromQuery}", new { quantity = fromBody }, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("errors").GetProperty("Quantity").GetArrayLength().ShouldBe(1);
    }

    [Theory]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData("Lampe", HttpStatusCode.OK)]
    public async Task ValidatedArgumentAfterUnvalidatedParameters_IsValidated(string name, HttpStatusCode expected)
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().PostAsJsonAsync("/api/items/after-context", new { name, quantity = 1 }, Token);

        response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task ValidRequest_ReachesTheHandler()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().PostAsJsonAsync("/api/items", new { name = "Lampe", quantity = 2 }, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("name").GetString().ShouldBe("Lampe");
    }

    [Fact]
    public async Task TwoInvalidArgumentsOfTheSameType_ReportEachMessageOnce()
    {
        await using var app = await TestApp.StartAsync();

        // Both arguments invalid, with the same message: it is reported once.
        var response = await app.GetTestClient().PostAsJsonAsync("/api/items/pair?quantity=0", new { quantity = 0 }, Token);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        errors.GetProperty("Quantity").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task DerivedArgument_IsValidatedByTheDeclaredTypeValidator()
    {
        await using var app = await TestApp.StartAsync();

        // The discriminator must come first: raw JSON keeps the order explicit.
        using var content = new StringContent("""{"$type":"circle","name":"","radius":2}""", System.Text.Encoding.UTF8, "application/json");
        var response = await app.GetTestClient().PostAsync("/api/items/shapes", content, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("Name", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task MissingOptionalArgument_IsNotValidated()
    {
        await using var app = await TestApp.StartAsync();

        using var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");
        var response = await app.GetTestClient().PostAsync("/api/items/optional", content, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetString().ShouldBe("none");
    }

    [Fact]
    public async Task RouteOutsideAValidatedGroup_IsNotValidated()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().PostAsJsonAsync("/api/unvalidated", new { name = "", quantity = 0 }, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApi_DeclaresTheValidationProblemOnlyOnValidatedRoutes()
    {
        await using var app = await TestApp.StartAsync("Local");

        var paths = (await ReadJsonAsync(await app.GetTestClient().GetAsync("/openapi/v1.json", Token))).GetProperty("paths");

        paths.GetProperty("/api/items").GetProperty("post").GetProperty("responses").TryGetProperty("400", out _).ShouldBeTrue();
        paths.GetProperty("/api/items/found").GetProperty("get").GetProperty("responses").TryGetProperty("400", out _).ShouldBeFalse();
        paths.GetProperty("/api/unvalidated").GetProperty("post").GetProperty("responses").TryGetProperty("400", out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(false, HttpStatusCode.NoContent)]
    [InlineData(true, HttpStatusCode.UnprocessableEntity)]
    public async Task ResultWithoutValue_ReturnsTheSuccessOrTheProblem(bool fail, HttpStatusCode expected)
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync($"/api/items/done/{fail}", Token);

        response.StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task Logs_AreJsonWithUtcTimestampsAndTraceIds()
    {
        await using var app = await TestApp.StartAsync();

        app.Services.GetRequiredService<IOptionsMonitor<ConsoleLoggerOptions>>().CurrentValue.FormatterName.ShouldBe(ConsoleFormatterNames.Json);
        var json = app.Services.GetRequiredService<IOptionsMonitor<JsonConsoleFormatterOptions>>().CurrentValue;
        json.UseUtcTimestamp.ShouldBeTrue();
        json.TimestampFormat.ShouldBe("yyyy-MM-ddTHH:mm:ss.fffZ");
        app.Services.GetRequiredService<IOptions<LoggerFactoryOptions>>().Value.ActivityTrackingOptions
            .ShouldBe(ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);
    }

    [Theory]
    [InlineData(ServiceErrorKind.NotFound, HttpStatusCode.NotFound)]
    [InlineData(ServiceErrorKind.Conflict, HttpStatusCode.Conflict)]
    [InlineData(ServiceErrorKind.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(ServiceErrorKind.Rule, HttpStatusCode.UnprocessableEntity)]
    public async Task ServiceError_ReturnsProblemDetailsWithItsStatus(ServiceErrorKind kind, HttpStatusCode expected)
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync($"/api/items/result/{kind}", Token);
        var problem = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(expected);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        problem.GetProperty("title").GetString().ShouldBe("Cas prévu");
        problem.GetProperty("detail").GetString().ShouldBe("Précision");
    }

    [Fact]
    public async Task InvalidServiceError_ReturnsValidationProblemPerField()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync($"/api/items/result/{ServiceErrorKind.Invalid}", Token);
        var problem = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        problem.GetProperty("title").GetString().ShouldBe("Entrée invalide");
        problem.GetProperty("errors").GetProperty("Name")[0].GetString().ShouldBe("Le nom est requis.");
    }

    [Fact]
    public async Task Success_ReturnsTheValueWithEnumsAsStrings()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync("/api/items/found", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("kind").GetString().ShouldBe("Conflict");
    }

    [Fact]
    public async Task Response_CarriesTheTraceId()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync("/api/items/found", Token);

        TraceIdOf(response).ShouldMatch("^[0-9a-f]{32}$");
    }

    [Fact]
    public async Task ProblemDetails_CarriesTheSameTraceIdAsTheHeader()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync($"/api/items/result/{ServiceErrorKind.NotFound}", Token);

        (await ReadJsonAsync(response)).GetProperty("traceId").GetString().ShouldBe(TraceIdOf(response));
    }

    [Fact]
    public async Task SuccessTypedAsAnInterface_ReturnsTheValue()
    {
        await using var app = await TestApp.StartAsync();

        var response = await app.GetTestClient().GetAsync("/api/items/list", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task OpenApi_DescribesEnumsByName()
    {
        await using var app = await TestApp.StartAsync("Local");

        var response = await app.GetTestClient().GetAsync("/openapi/v1.json", Token);
        var kind = (await ReadJsonAsync(response)).GetProperty("components").GetProperty("schemas").GetProperty(nameof(ServiceErrorKind));

        kind.GetProperty("enum").EnumerateArray().Select(value => value.GetString()).ShouldContain(nameof(ServiceErrorKind.Conflict));
    }

    [Theory]
    [InlineData("Local", HttpStatusCode.OK)]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task OpenApiAndScalar_AreServedOnlyLocally(string environment, HttpStatusCode expected)
    {
        await using var app = await TestApp.StartAsync(environment);
        var client = app.GetTestClient();

        (await client.GetAsync("/openapi/v1.json", Token)).StatusCode.ShouldBe(expected);
        (await client.GetAsync("/scalar/", Token)).StatusCode.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    [InlineData("http://collector:4317", true)]
    public void OtlpExport_IsEnabledOnlyWithAnEndpoint(string? endpoint, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OTEL_EXPORTER_OTLP_ENDPOINT"] = endpoint })
            .Build();

        HostingBuilderExtensions.IsOtlpExportEnabled(configuration).ShouldBe(expected);
    }

    [Theory]
    [InlineData("/healthz", true)]
    [InlineData("/ready", true)]
    [InlineData("/healthz/details", true)]
    [InlineData("/healthzz", false)]
    [InlineData("/api/items", false)]
    public void IsProbe_RecognizesOnlyTheProbes(string path, bool expected) =>
        HostingApplicationExtensions.IsProbe(path).ShouldBe(expected);

    private static string TraceIdOf(HttpResponseMessage response) =>
        response.Headers.GetValues(HostingApplicationExtensions.TraceIdHeader).Single();

    private static void AddFailingCheck(Microsoft.AspNetCore.Builder.WebApplicationBuilder builder) =>
        builder.Services.AddHealthChecks().AddCheck("database", () => HealthCheckResult.Unhealthy("injoignable"));

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        JsonElement.Parse(await response.Content.ReadAsStringAsync(Token));
}
