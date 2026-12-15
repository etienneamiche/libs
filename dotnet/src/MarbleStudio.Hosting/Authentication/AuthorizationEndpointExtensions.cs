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
            [.. user.Permissions.Order(StringComparer.Ordinal)],
            user.IsImpersonated ? user.RealUser : null));

    /// <summary>
    /// Maps <c>GET <paramref name="pattern"/>?search=&amp;limit=</c>, the users of the directory an impersonation
    /// can target, for « Naviguer en tant que… ». Requires <see cref="Impersonation.Permission"/>; answers 501
    /// without a directory. <c>limit</c> goes from 1 to 100, 20 by default.
    /// </summary>
    public static RouteHandlerBuilder MapUserDirectory(this IEndpointRouteBuilder endpoints, string pattern = "/users") =>
        endpoints.MapGet(pattern, SearchUsersAsync)
            .WithName("SearchUsers")
            .RequirePermission(Impersonation.Permission)
            .ProducesProblems(StatusCodes.Status501NotImplemented);

    private static async Task<Results<Ok<IReadOnlyList<UserSummary>>, ProblemHttpResult>> SearchUsersAsync(
        HttpContext context,
        string? search,
        int? limit,
        CancellationToken cancellationToken)
    {
        if (UserDirectoryResolver.Resolve(context) is not { } directory)
        {
            return TypedResults.Problem(detail: UserDirectoryResolver.Missing, statusCode: StatusCodes.Status501NotImplemented);
        }
        var users = await directory.SearchAsync(search, Math.Clamp(limit ?? 20, 1, 100), cancellationToken);
        return TypedResults.Ok(users);
    }
}
