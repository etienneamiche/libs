using System.Reflection;
using System.Text.Json.Serialization;
using FluentValidation;
using MarbleStudio.Hosting.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MarbleStudio.Hosting;

/// <summary>The foundation of an ecosystem .NET backend: service registration.</summary>
public static class HostingBuilderExtensions
{
    /// <summary>
    /// Registers JSON logs, OpenTelemetry, Problem Details, FluentValidation validators, probes, OpenAPI,
    /// JSON enums as strings and, when <see cref="MarbleStudioOptions.UseAuthentication"/> is set, authentication. Pair it with <see cref="HostingApplicationExtensions.UseMarbleStudioDefaults"/>;
    /// validation applies to the endpoints marked by <see cref="ValidationEndpointExtensions.WithFluentValidation"/>.
    /// </summary>
    public static WebApplicationBuilder AddMarbleStudioDefaults(this WebApplicationBuilder builder, Action<MarbleStudioOptions>? configure = null)
    {
        var options = new MarbleStudioOptions();
        configure?.Invoke(options);

        AddJsonLogs(builder);
        AddTelemetry(builder, options.ServiceName ?? builder.Environment.ApplicationName);

        builder.Services.AddProblemDetails(problem => problem.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = HostingApplicationExtensions.CurrentTraceId(context.HttpContext));
        builder.Services.AddHealthChecks();
        builder.Services.AddOpenApi();

        var validatorAssemblies = options.ValidatorAssemblies.Count > 0
            ? options.ValidatorAssemblies
            : [Assembly.Load(builder.Environment.ApplicationName)];
        builder.Services.AddValidatorsFromAssemblies(validatorAssemblies, includeInternalTypes: true);
        // Read by the endpoints and by OpenAPI: enums are written and documented by name.
        builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        if (options.Authentication is { } rolePermissions)
        {
            AuthenticationRegistration.AddMarbleStudioAuthentication(builder, rolePermissions);
        }

        return builder;
    }

    /// <summary>True when OTLP export is requested (<c>OTEL_EXPORTER_OTLP_ENDPOINT</c> variable).</summary>
    internal static bool IsOtlpExportEnabled(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

    private static void AddJsonLogs(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(json =>
        {
            json.IncludeScopes = true;
            json.UseUtcTimestamp = true;
            json.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
        });
        builder.Logging.Configure(logging => logging.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId);
    }

    private static void AddTelemetry(WebApplicationBuilder builder, string serviceName)
    {
        var telemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(aspNet => aspNet.Filter = context => !HostingApplicationExtensions.IsProbe(context.Request.Path))
                .AddHttpClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation());

        if (IsOtlpExportEnabled(builder.Configuration))
        {
            telemetry.UseOtlpExporter();
        }
    }
}
