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
        var api = app.MapGroup("/api").ProducesAuthProblems();
        api.MapCurrentUser();
        api.MapGet("/profile", (ICurrentUser user) => TypedResults.Ok(user.Name));
        api.MapGet("/notes", () => TypedResults.Ok("read")).RequirePermission(Read);
        api.MapPost("/notes", () => TypedResults.Ok("written")).RequirePermission(Write);
        api.MapGet("/public", (ICurrentUser user) => TypedResults.Ok(user.IsAuthenticated ? user.Id : "anonymous")).AllowAnonymous();
    }
}
