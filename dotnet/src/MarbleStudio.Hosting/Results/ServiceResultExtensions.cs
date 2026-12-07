using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MarbleStudio.Hosting.Results;

/// <summary>Turns a service result into an HTTP response, in a controller.</summary>
public static class ServiceResultExtensions
{
    /// <summary>The success response, or the Problem Details of the expected case.</summary>
    public static IActionResult ToActionResult<T>(this ServiceResult<T> result, ControllerBase controller, Func<T, IActionResult> onSuccess) =>
        result.Match(onSuccess, controller.ToProblem);

    /// <summary>The success response, or the Problem Details of the expected case.</summary>
    public static IActionResult ToActionResult(this ServiceResult result, ControllerBase controller, Func<IActionResult> onSuccess) =>
        result.Match(onSuccess, controller.ToProblem);

    /// <summary>The Problem Details of an expected case: <see cref="ValidationProblemDetails"/> for invalid input.</summary>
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

    /// <summary>The HTTP status code of an expected case.</summary>
    public static int StatusCodeOf(ServiceErrorKind kind) => kind switch
    {
        ServiceErrorKind.NotFound => StatusCodes.Status404NotFound,
        ServiceErrorKind.Conflict => StatusCodes.Status409Conflict,
        ServiceErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ServiceErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ServiceErrorKind.Rule => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown expected case."),
    };
}
