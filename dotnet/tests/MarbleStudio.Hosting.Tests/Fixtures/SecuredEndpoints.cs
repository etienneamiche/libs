using MarbleStudio.Hosting.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MarbleStudio.Hosting.Tests.Fixtures;

/// <summary>Routes of the authentication tests. Without authentication, they are open like any route.</summary>
internal static class SecuredEndpoints
{
    public const string Read = "Notes.Read";
    public const string Write = "Notes.Write";

    public static void MapSecured(this IEndpointRouteBuilder app)
    {
        // ProducesAuthProblems on a sub-group only: /api/me and the permission routes must declare their own 401.
        var api = app.MapGroup("/api");
        api.MapCurrentUser();
        api.MapGroup("/profile").ProducesAuthProblems().MapGet("", (ICurrentUser user) => TypedResults.Ok(user.Name));
        api.MapGet("/notes", () => TypedResults.Ok("read")).RequirePermission(Read);
        api.MapPost("/notes", () => TypedResults.Ok("written")).RequirePermission(Write);
        api.MapGet("/public", (ICurrentUser user) => TypedResults.Ok(user.IsAuthenticated ? user.Id : "anonymous")).AllowAnonymous();
    }
}
