using MarbleStudio.Hosting.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MarbleStudio.Hosting.Tests.Fixtures;

/// <summary>A minimal app on the foundation, served in memory. Its routes and validators are those of this project.</summary>
internal static class TestApp
{
    public static async Task<WebApplication> StartAsync(
        string environment = "Production",
        Action<WebApplicationBuilder>? configure = null,
        Action<MarbleStudioOptions>? options = null,
        IDictionary<string, string?>? settings = null,
        Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
            ApplicationName = typeof(TestApp).Assembly.GetName().Name,
        });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Configuration.AddInMemoryCollection(settings ?? new Dictionary<string, string?>());
        builder.AddMarbleStudioDefaults(options);
        configure?.Invoke(builder);

        var app = builder.Build();
        app.UseMarbleStudioDefaults();
        app.MapItems();
        if (app.Services.GetService<RolePermissions>() is not null)
        {
            app.MapSecured();
        }
        map?.Invoke(app);
        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }
}
