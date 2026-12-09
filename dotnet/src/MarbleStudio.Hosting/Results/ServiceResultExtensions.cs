using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MarbleStudio.Hosting.Results;

/// <summary>Turns a service result into a minimal API response (<see cref="TypedResults"/>).</summary>
public static class ServiceResultExtensions
{
    /// <summary>The success response, or the Problem Details of the expected case.</summary>
    public static Results<TSuccess, ProblemHttpResult> ToResult<T, TSuccess>(this ServiceResult<T> result, Func<T, TSuccess> onSuccess)
        where TSuccess : IResult
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Match<Results<TSuccess, ProblemHttpResult>>(value => onSuccess(value), error => error.ToProblem());
    }

    /// <summary>The success response, or the Problem Details of the expected case.</summary>
    public static Results<TSuccess, ProblemHttpResult> ToResult<TSuccess>(this ServiceResult result, Func<TSuccess> onSuccess)
        where TSuccess : IResult
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Match<Results<TSuccess, ProblemHttpResult>>(() => onSuccess(), error => error.ToProblem());
    }

    /// <summary>The Problem Details of an expected case: <see cref="HttpValidationProblemDetails"/> for invalid input.</summary>
    public static ProblemHttpResult ToProblem(this ServiceError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (error.Kind == ServiceErrorKind.Invalid)
        {
            var errors = error.Errors.ToDictionary(field => field.Key, field => field.Value.ToArray());
            return TypedResults.Problem(new HttpValidationProblemDetails(errors)
            {
                Title = error.Title,
                Detail = error.Detail,
                Status = StatusCodes.Status400BadRequest,
            });
        }

        return TypedResults.Problem(detail: error.Detail, statusCode: StatusCodeOf(error.Kind), title: error.Title);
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
