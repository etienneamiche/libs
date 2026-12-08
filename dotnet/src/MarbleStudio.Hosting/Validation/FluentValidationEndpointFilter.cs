using System.Reflection;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace MarbleStudio.Hosting.Validation;

/// <summary>
/// Validates each handler argument whose declared parameter type has a registered FluentValidation validator.
/// On failure the handler does not run: the response is a <see cref="HttpValidationProblemDetails"/> (400) with errors
/// per field. Keys are the validator's property names, without the parameter name; collections are not validated
/// item by item.
/// </summary>
internal static class FluentValidationEndpointFilter
{
    private static readonly string[] ProblemContentTypes = ["application/problem+json"];

    /// <summary>The filter of one endpoint, or the endpoint itself when none of its parameters has a validator.</summary>
    public static EndpointFilterDelegate Create(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var validated = ValidatedParameters(context.MethodInfo, context.ApplicationServices);
        if (validated.Count == 0)
        {
            return next;
        }

        return async invocation =>
        {
            var errors = new Dictionary<string, List<string>>();
            foreach (var (index, validatorType) in validated)
            {
                if (invocation.Arguments[index] is not { } argument)
                {
                    continue;
                }

                var validator = (IValidator)invocation.HttpContext.RequestServices.GetRequiredService(validatorType);
                var result = await validator.ValidateAsync(new ValidationContext<object>(argument), invocation.HttpContext.RequestAborted);
                foreach (var failure in result.Errors)
                {
                    AddError(errors, failure.PropertyName, failure.ErrorMessage);
                }
            }

            if (errors.Count == 0)
            {
                return await next(invocation);
            }

            // Same path as ServiceError.ToProblem: written by the Problem Details service, trace id included.
            return TypedResults.Problem(new HttpValidationProblemDetails(errors.ToDictionary(error => error.Key, error => error.Value.ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
            });
        };
    }

    /// <summary>Declares the 400 response in OpenAPI on endpoints that have a validated parameter.</summary>
    public static void AddMetadata(EndpointBuilder endpoint)
    {
        var method = endpoint.Metadata.OfType<MethodInfo>().FirstOrDefault();
        if (method is not null && ValidatedParameters(method, endpoint.ApplicationServices).Count > 0)
        {
            endpoint.Metadata.Add(new ProducesResponseTypeMetadata(
                StatusCodes.Status400BadRequest, typeof(HttpValidationProblemDetails), ProblemContentTypes));
        }
    }

    private static List<(int Index, Type ValidatorType)> ValidatedParameters(MethodInfo method, IServiceProvider services)
    {
        var registry = services.GetRequiredService<IServiceProviderIsService>();
        return
        [
            .. method.GetParameters()
                .Select((parameter, index) => (Index: index, ValidatorType: typeof(IValidator<>).MakeGenericType(parameter.ParameterType)))
                .Where(candidate => registry.IsService(candidate.ValidatorType)),
        ];
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var messages))
        {
            errors[key] = messages = [];
        }
        if (!messages.Contains(message))
        {
            messages.Add(message);
        }
    }
}
