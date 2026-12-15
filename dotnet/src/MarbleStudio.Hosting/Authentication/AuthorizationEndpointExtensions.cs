using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Permissions and the current user on minimal API endpoints.</summary>
public static class AuthorizationEndpointExtensions
{
    /// <summary>
    /// Requires <paramref name="permission"/>: 403 without it, both declared in OpenAPI with the 401. The
    /// permission must be granted by a role of <see cref="MarbleStudioOptions.UseAuthentication"/>, otherwise
    /// the app refuses to start.
    /// </summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        builder.RequireAuthorization(permission);
        return builder.ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
    }

    /// <summary>
    /// Declares in OpenAPI the 401 answered as Problem Details, for a group of routes protected by the
    /// fallback policy: <c>api.ProducesAuthProblems()</c>.
    /// </summary>
    public static TBuilder ProducesAuthProblems<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.ProducesProblems(StatusCodes.Status401Unauthorized);

    private static TBuilder ProducesProblems<TBuilder>(this TBuilder builder, params int[] codes)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.Add(endpoint =>
        {
            foreach (var code in codes)
            {
                endpoint.Metadata.Add(new ProducesResponseTypeMetadata(code, typeof(ProblemDetails), ["application/problem+json"]));
            }
        });
        return builder;
    }

    /// <summary>Maps <c>GET <paramref name="pattern"/></c>, the current user with its roles and permissions, for the front.</summary>
    public static RouteHandlerBuilder MapCurrentUser(this IEndpointRouteBuilder endpoints, string pattern = "/me") =>
        endpoints.MapGet(pattern, GetCurrentUser).WithName("GetCurrentUser").ProducesAuthProblems();

    private static Ok<CurrentUserResponse> GetCurrentUser(ICurrentUser user) =>
        TypedResults.Ok(new CurrentUserResponse(
            user.Id,
            user.Name,
            user.Email,
            [.. user.Roles.Order(StringComparer.Ordinal)],
            [.. user.Permissions.Order(StringComparer.Ordinal)]));
}
