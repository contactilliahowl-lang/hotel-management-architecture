using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.DependencyInjection;
namespace HotelManagement.WebApi;

public static class ValidationFilter
{
    public const string Title = "Вхідні дані не пройшли валідацію.";

    public static EndpointFilterDelegate Factory(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var registry = context.ApplicationServices.GetRequiredService<IServiceProviderIsService>();
        var validated = context.MethodInfo.GetParameters()
            .Select((parameter, index) => (index, validatorType: typeof(IValidator<>).MakeGenericType(parameter.ParameterType)))
            .Where(p => registry.IsService(p.validatorType))
            .ToArray();
        if (validated.Length == 0) return next;

        return async invocation =>
        {
            var failures = new List<ValidationFailure>();
            foreach (var (index, validatorType) in validated)
            {
                if (invocation.Arguments[index] is not { } argument) continue;
                // валідатор Scoped, тому беремо його з контейнера запиту
                var validator = (IValidator)invocation.HttpContext.RequestServices.GetRequiredService(validatorType);
                var result = await validator.ValidateAsync(new ValidationContext<object>(argument),
                    invocation.HttpContext.RequestAborted);
                failures.AddRange(result.Errors);
            }
            if (failures.Count == 0) return await next(invocation);

            var errors = failures
                .GroupBy(f => JsonNamingPolicy.CamelCase.ConvertName(f.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).Distinct().ToArray());
            return TypedResults.ValidationProblem(errors, title: Title);
        };
    }
}
