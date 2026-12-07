using System.Reflection;

namespace MarbleStudio.Hosting;

/// <summary>Settings of <see cref="HostingBuilderExtensions.AddMarbleStudioDefaults"/>.</summary>
public sealed class MarbleStudioOptions
{
    /// <summary>Service name in traces and metrics. Defaults to the application name.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Assemblies scanned for FluentValidation validators. Defaults to the application assembly.</summary>
    public IList<Assembly> ValidatorAssemblies { get; } = [];
}
