using System.Reflection;
using System.Text.Json.Serialization;
using FluentValidation;
using MarbleStudio.Hosting.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MarbleStudio.Hosting;

/// <summary>Le socle d'un backend .NET de l'écosystème, côté services.</summary>
public static class HostingBuilderExtensions
{
    /// <summary>
    /// Branche les logs JSON, OpenTelemetry, Problem Details, les contrôleurs avec la validation FluentValidation,
    /// les sondes et OpenAPI. À compléter par <see cref="HostingApplicationExtensions.UseMarbleStudioDefaults"/>.
    /// </summary>
    public static WebApplicationBuilder AddMarbleStudioDefaults(this WebApplicationBuilder builder, Action<MarbleStudioOptions>? configure = null)
    {
        var options = new MarbleStudioOptions();
        configure?.Invoke(options);

        AddJsonLogs(builder);
        AddTelemetry(builder, options.ServiceName ?? builder.Environment.ApplicationName);

        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks();
        builder.Services.AddOpenApi();

        var validatorAssemblies = options.ValidatorAssemblies.Count > 0
            ? options.ValidatorAssemblies
            : [Assembly.Load(builder.Environment.ApplicationName)];
        builder.Services.AddValidatorsFromAssemblies(validatorAssemblies, includeInternalTypes: true);
        builder.Services
            .AddControllers(mvc => mvc.Filters.Add<FluentValidationFilter>())
            .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        return builder;
    }

    /// <summary>Vrai si l'export OTLP est demandé (variable <c>OTEL_EXPORTER_OTLP_ENDPOINT</c>).</summary>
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
