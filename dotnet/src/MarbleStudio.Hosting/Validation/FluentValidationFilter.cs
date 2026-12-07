using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace MarbleStudio.Hosting.Validation;

/// <summary>
/// Validates each action argument whose declared parameter type has a registered FluentValidation validator.
/// On failure the action does not run: the response is a <see cref="ValidationProblemDetails"/> (400) with errors
/// per field. Keys are the validator's property names, without the parameter name; collections are not validated
/// item by item.
/// </summary>
internal sealed class FluentValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        foreach (var parameter in context.ActionDescriptor.Parameters)
        {
            if (!context.ActionArguments.TryGetValue(parameter.Name, out var argument) || argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(parameter.ParameterType);
            if (services.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            foreach (var failure in result.Errors)
            {
                AddError(context, failure.PropertyName, failure.ErrorMessage);
            }
        }

        if (context.ModelState.IsValid)
        {
            await next();
            return;
        }

        var factory = services.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest);
        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
    }

    private static void AddError(ActionExecutingContext context, string key, string message)
    {
        var alreadyThere = context.ModelState.TryGetValue(key, out var entry)
            && entry.Errors.Any(error => error.ErrorMessage == message);
        if (!alreadyThere)
        {
            context.ModelState.AddModelError(key, message);
        }
    }
}
