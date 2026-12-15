using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Permissions and the current user on minimal API endpoints.</summary>
public static class AuthorizationEndpointExtensions
{
    /// <summary>
    /// Requires <paramref name="permission"/>: 403 without it. The permission must be granted by a role of
    /// <see cref="MarbleStudioOptions.UseAuthentication"/>, otherwise the request fails with an unknown policy.
    /// </summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        return builder.RequireAuthorization(permission);
    }

    /// <summary>Maps <c>GET <paramref name="pattern"/></c>, the current user with its roles and permissions, for the front.</summary>
    public static RouteHandlerBuilder MapCurrentUser(this IEndpointRouteBuilder endpoints, string pattern = "/me") =>
        endpoints.MapGet(pattern, GetCurrentUser).WithName("GetCurrentUser");

    private static Ok<CurrentUserResponse> GetCurrentUser(ICurrentUser user) =>
        TypedResults.Ok(new CurrentUserResponse(
            user.Id,
            user.Name,
            user.Email,
            [.. user.Roles.Order(StringComparer.Ordinal)],
            [.. user.Permissions.Order(StringComparer.Ordinal)]));
}
