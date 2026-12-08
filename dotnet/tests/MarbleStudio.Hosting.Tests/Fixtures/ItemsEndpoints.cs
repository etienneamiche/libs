using MarbleStudio.Hosting.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace MarbleStudio.Hosting.Tests.Fixtures;

/// <summary>The routes of the test app, in a validated group, plus one route outside it.</summary>
internal static class ItemsEndpoints
{
    public static void MapItems(this IEndpointRouteBuilder app)
    {
        var items = app.MapGroup("/api/items").WithFluentValidation();

        items.MapPost("", (CreateItemRequest request) => TypedResults.Ok(request));
        items.MapPost("pair", ([AsParameters] ItemQuery first, ItemQuery second) => TypedResults.Ok(first.Quantity + second.Quantity));
        items.MapPost("after-context", (HttpContext context, CancellationToken cancellationToken, CreateItemRequest request) => TypedResults.Ok(request.Name));
        items.MapPost("shapes", (ShapeRequest shape) => TypedResults.Ok(shape.Name));
        items.MapPost("optional", (CreateItemRequest? request) => TypedResults.Ok(request is null ? "none" : request.Name));
        items.MapGet("boom", Boom);
        items.MapGet("result/{kind}", Result);
        items.MapGet("list", List);
        items.MapGet("found", Found);
        items.MapGet("done/{fail:bool}", Done);

        app.MapPost("/api/unvalidated", (CreateItemRequest request) => TypedResults.Ok(request.Name));
    }

    private static Ok Boom(HttpContext context) =>
        throw new InvalidOperationException($"détail interne à ne jamais montrer ({context.TraceIdentifier})");

    private static Results<Ok<string>, ProblemHttpResult> Result(ServiceErrorKind kind)
    {
        ServiceResult<string> result = kind == ServiceErrorKind.Invalid
            ? ServiceError.Invalid("Entrée invalide", new Dictionary<string, IReadOnlyList<string>> { ["Name"] = ["Le nom est requis."] })
            : new ServiceError(kind, "Cas prévu", "Précision");
        return result.ToResult(TypedResults.Ok);
    }

    private static Results<Ok<IReadOnlyList<string>>, ProblemHttpResult> List()
    {
        IReadOnlyList<string> names = ["Lampe", "Table"];
        return ServiceResult.Success(names).ToResult(TypedResults.Ok);
    }

    private static Results<Ok<ItemResponse>, ProblemHttpResult> Found()
    {
        ServiceResult<ItemResponse> result = new ItemResponse("Lampe", ServiceErrorKind.Conflict);
        return result.ToResult(TypedResults.Ok);
    }

    private static Results<NoContent, ProblemHttpResult> Done(bool fail)
    {
        var result = fail ? ServiceResult.Failure(ServiceError.Rule("Déjà fait")) : ServiceResult.Success();
        return result.ToResult(TypedResults.NoContent);
    }
}
