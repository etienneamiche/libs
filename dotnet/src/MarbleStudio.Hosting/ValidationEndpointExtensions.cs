using MarbleStudio.Hosting.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace MarbleStudio.Hosting;

/// <summary>FluentValidation on minimal API endpoints.</summary>
public static class ValidationEndpointExtensions
{
    /// <summary>
    /// Validates the arguments of every endpoint of the builder, usually a route group
    /// (<c>app.MapGroup("/api").WithFluentValidation()</c>), with the validators registered by
    /// <see cref="HostingBuilderExtensions.AddMarbleStudioDefaults"/>. An invalid input gives a 400
    /// <see cref="HttpValidationProblemDetails"/> with errors per field, declared in OpenAPI.
    /// </summary>
    public static TBuilder WithFluentValidation<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.AddEndpointFilterFactory(FluentValidationEndpointFilter.Create);
        builder.Add(FluentValidationEndpointFilter.AddMetadata);
        return builder;
    }
}
