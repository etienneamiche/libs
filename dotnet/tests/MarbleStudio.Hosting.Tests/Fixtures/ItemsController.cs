using MarbleStudio.Hosting.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MarbleStudio.Hosting.Tests.Fixtures;

[ApiController]
[Route("api/items")]
public sealed class ItemsController : ControllerBase
{
    [HttpPost]
    public IActionResult Create(CreateItemRequest request) => Ok(request);

    [HttpGet("pair")]
    public IActionResult Pair([FromQuery] ItemQuery first, [FromQuery] ItemQuery second) => Ok(first.Quantity + second.Quantity);

    [HttpPost("shapes")]
    public IActionResult Shape(ShapeRequest shape) => Ok(shape.Name);

    [HttpPost("optional")]
    public IActionResult Optional([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateItemRequest? request) =>
        Ok(request is null ? "none" : request.Name);

    [HttpGet("boom")]
    public IActionResult Boom() => throw new InvalidOperationException($"détail interne à ne jamais montrer ({HttpContext.TraceIdentifier})");

    [HttpGet("result/{kind}")]
    public IActionResult Result(ServiceErrorKind kind)
    {
        ServiceResult<string> result = kind == ServiceErrorKind.Invalid
            ? ServiceError.Invalid("Entrée invalide", new Dictionary<string, IReadOnlyList<string>> { ["Name"] = ["Le nom est requis."] })
            : new ServiceError(kind, "Cas prévu", "Précision");
        return result.ToActionResult(this, Ok);
    }

    [HttpGet("list")]
    public IActionResult List()
    {
        IReadOnlyList<string> names = ["Lampe", "Table"];
        return ServiceResult.Success(names).ToActionResult(this, Ok);
    }

    [HttpGet("found")]
    [ProducesResponseType<ItemResponse>(StatusCodes.Status200OK)]
    public IActionResult Found()
    {
        ServiceResult<ItemResponse> result = new ItemResponse("Lampe", ServiceErrorKind.Conflict);
        return result.ToActionResult(this, Ok);
    }
}
