using System.Reflection;

namespace MarbleStudio.Hosting;

/// <summary>Réglages de <see cref="HostingBuilderExtensions.AddMarbleStudioDefaults"/>.</summary>
public sealed class MarbleStudioOptions
{
    /// <summary>Nom du service dans les traces et les métriques. Par défaut : le nom de l'application.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Assemblies où chercher les validateurs FluentValidation. Par défaut : celle de l'application.</summary>
    public IList<Assembly> ValidatorAssemblies { get; } = [];
}
