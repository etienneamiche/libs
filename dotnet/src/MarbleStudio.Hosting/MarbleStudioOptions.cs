using System.Reflection;
using MarbleStudio.Hosting.Authentication;

namespace MarbleStudio.Hosting;

/// <summary>Settings of <see cref="HostingBuilderExtensions.AddMarbleStudioDefaults"/>.</summary>
public sealed class MarbleStudioOptions
{
    /// <summary>Service name in traces and metrics. Defaults to the application name.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Assemblies scanned for FluentValidation validators. Defaults to the application assembly.</summary>
    public IList<Assembly> ValidatorAssemblies { get; } = [];

    /// <summary>The role table, set by <see cref="UseAuthentication"/>; null for an app without authentication.</summary>
    internal RolePermissions? Authentication { get; private set; }

    /// <summary>
    /// Turns authentication on: every endpoint then requires a signed-in user, unless it allows anonymous
    /// access. The mode and its settings come from the <c>MarbleStudio:Auth</c> configuration section;
    /// <paramref name="configure"/> grants the permissions of each role.
    /// </summary>
    public MarbleStudioOptions UseAuthentication(Action<RolePermissions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var rolePermissions = new RolePermissions();
        configure(rolePermissions);
        Authentication = rolePermissions;
        return this;
    }
}
