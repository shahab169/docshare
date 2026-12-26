using DocShare.WebApi.ApiHelpers;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DocShare.WebApi.Filters;

/// <summary>Runs the FluentValidation validator of every action argument that has one, before the action.</summary>
public sealed class FluentValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;

    public FluentValidationFilter(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // A missing or malformed body never reaches a validator. Its messages name internal types, so they are not shown.
        if (!context.ModelState.IsValid)
        {
            Refuse(context, [new ErrorObject("The request couldn't be read. Check what was sent.", "Validation Failed", "ModelValidationException")]);
            return;
        }

        var failures = new List<ValidationFailure>();
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
                continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (_serviceProvider.GetService(validatorType) is not IValidator validator)
                continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            await next();
            return;
        }

        Refuse(context, failures
            .Select(failure => new ErrorObject(
                failure.ErrorMessage,
                title: "Validation Failed",
                type: "ModelValidationException",
                showToast: true,
                key: failure.PropertyName))
            .ToList());
    }

    private static void Refuse(ActionExecutingContext context, List<ErrorObject> errors)
        => context.Result = new BadRequestObjectResult(new ApiResponseObject(errors));
}
