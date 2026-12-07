using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MarbleStudio.Hosting.Results;

/// <summary>Traduction d'un <see cref="ServiceResult{T}"/> en réponse HTTP, dans un contrôleur.</summary>
public static class ServiceResultExtensions
{
    /// <summary>La réponse de succès, ou le Problem Details du cas prévu.</summary>
    public static IActionResult ToActionResult<T>(this ServiceResult<T> result, ControllerBase controller, Func<T, IActionResult> onSuccess) =>
        result.Match(onSuccess, controller.ToProblem);

    /// <summary>La réponse de succès, ou le Problem Details du cas prévu.</summary>
    public static IActionResult ToActionResult(this ServiceResult result, ControllerBase controller, Func<IActionResult> onSuccess) =>
        result.Match(onSuccess, controller.ToProblem);

    /// <summary>Le Problem Details d'un cas prévu : <see cref="ValidationProblemDetails"/> pour une entrée invalide.</summary>
    public static IActionResult ToProblem(this ControllerBase controller, ServiceError error)
    {
        if (error.Kind == ServiceErrorKind.Invalid)
        {
            var modelState = new ModelStateDictionary();
            foreach (var (field, messages) in error.Errors)
            {
                foreach (var message in messages)
                {
                    modelState.AddModelError(field, message);
                }
            }
            return controller.ValidationProblem(detail: error.Detail, title: error.Title, modelStateDictionary: modelState);
        }

        return controller.Problem(detail: error.Detail, statusCode: StatusCodeOf(error.Kind), title: error.Title);
    }

    /// <summary>Le code HTTP d'un cas prévu.</summary>
    public static int StatusCodeOf(ServiceErrorKind kind) => kind switch
    {
        ServiceErrorKind.NotFound => StatusCodes.Status404NotFound,
        ServiceErrorKind.Conflict => StatusCodes.Status409Conflict,
        ServiceErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ServiceErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ServiceErrorKind.Rule => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Cas prévu inconnu."),
    };
}
