using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace MarbleStudio.Hosting;

/// <summary>Le socle d'un backend .NET de l'écosystème, côté pipeline HTTP.</summary>
public static class HostingApplicationExtensions
{
    /// <summary>En-tête de réponse qui porte l'identifiant de trace W3C de la requête.</summary>
    public const string TraceIdHeader = "X-Trace-Id";

    /// <summary>Sonde de vie : le processus répond.</summary>
    public const string LivenessPath = "/healthz";

    /// <summary>Sonde de disponibilité : l'app est prête à servir, dépendances comprises.</summary>
    public const string ReadinessPath = "/ready";

    /// <summary>
    /// Gestionnaire d'exceptions en Problem Details, identifiant de trace en réponse, sondes, OpenAPI et Scalar
    /// en local (environnements Local et Development), puis les contrôleurs.
    /// </summary>
    public static WebApplication UseMarbleStudioDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.Use((context, next) =>
        {
            if (Activity.Current is { } activity)
            {
                context.Response.Headers[TraceIdHeader] = activity.TraceId.ToString();
            }
            return next(context);
        });

        app.MapHealthChecks(LivenessPath, new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks(ReadinessPath).AllowAnonymous();

        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Local"))
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }

        app.MapControllers();
        return app;
    }

    internal static bool IsProbe(PathString path) =>
        path.StartsWithSegments(LivenessPath) || path.StartsWithSegments(ReadinessPath);
}
