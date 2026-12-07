using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace MarbleStudio.Hosting.Tests.Fixtures;

/// <summary>Une app minimale avec le socle, servie en mémoire. Ses contrôleurs et validateurs sont ceux de ce projet.</summary>
internal static class TestApp
{
    public static async Task<WebApplication> StartAsync(string environment = "Production", Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
            ApplicationName = typeof(TestApp).Assembly.GetName().Name,
        });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.AddMarbleStudioDefaults();
        configure?.Invoke(builder);

        var app = builder.Build();
        app.UseMarbleStudioDefaults();
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }
}
