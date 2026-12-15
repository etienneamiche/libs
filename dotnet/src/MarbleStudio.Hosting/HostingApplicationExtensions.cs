using System.Diagnostics;
using MarbleStudio.Hosting.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace MarbleStudio.Hosting;

/// <summary>The foundation of an ecosystem .NET backend: HTTP pipeline.</summary>
public static class HostingApplicationExtensions
{
    /// <summary>Response header carrying the W3C trace id of the request.</summary>
    public const string TraceIdHeader = "X-Trace-Id";

    /// <summary>Liveness probe: the process answers.</summary>
    public const string LivenessPath = "/healthz";

    /// <summary>Readiness probe: the app is ready to serve, dependencies included.</summary>
    public const string ReadinessPath = "/ready";

    /// <summary>
    /// Exception handler with Problem Details, trace id on every response, routing, probes, OpenAPI and Scalar
    /// in the Local and Development environments, then authentication, impersonation and authorization when
    /// the app turned them on. The app maps its endpoints afterwards.
    /// </summary>
    public static WebApplication UseMarbleStudioDefaults(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            // Set when the response starts: the exception handler clears headers set earlier.
            context.Response.OnStarting(() =>
            {
                if (CurrentTraceId(context) is { } traceId)
                {
                    context.Response.Headers[TraceIdHeader] = traceId;
                }
                return Task.CompletedTask;
            });
            return next(context);
        });
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRouting();
        if (app.Services.GetService<RolePermissions>() is not null)
        {
            app.UseAuthentication();
            app.UseMiddleware<ImpersonationMiddleware>();
            app.UseAuthorization();
            // Read at startup, once the app has mapped its routes.
            app.Services.GetRequiredService<PermissionPolicyCheck.AppEndpoints>().Sources = ((IEndpointRouteBuilder)app).DataSources;
        }

        app.MapHealthChecks(LivenessPath, new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks(ReadinessPath).AllowAnonymous();

        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Local"))
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }

        return app;
    }

    /// <summary>The W3C trace id of the request (32 hex characters), the same in the header and in Problem Details.</summary>
    internal static string? CurrentTraceId(HttpContext context) =>
        (context.Features.Get<IHttpActivityFeature>()?.Activity ?? Activity.Current)?.TraceId.ToString();

    internal static bool IsProbe(PathString path) =>
        path.StartsWithSegments(LivenessPath) || path.StartsWithSegments(ReadinessPath);
}
