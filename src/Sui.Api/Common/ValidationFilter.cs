using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Sui.Shared.Errors;

namespace Sui.Api.Common;

/// <summary>
/// Valida el cuerpo de la petición con los atributos de Sui.Shared ([Required], [EmailAddress]...).
/// Si algo no es válido, responde 400 con un ValidationProblem y no llega a ejecutar el endpoint.
/// </summary>
public sealed class ValidationFilter<TRequest> : IEndpointFilter where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            // Cuerpo opcional ausente (por ejemplo, el refresh de la web, que usa la cookie).
            return await next(context);
        }

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            request, new ValidationContext(request), results, validateAllProperties: true);

        if (isValid)
        {
            return await next(context);
        }

        return TypedResults.ValidationProblem(
            ToErrorDictionary(results),
            title: "Hay datos no válidos.",
            extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.ValidationFailed });
    }

    private static Dictionary<string, string[]> ToErrorDictionary(List<ValidationResult> results)
    {
        var errors = new Dictionary<string, List<string>>();

        foreach (var result in results)
        {
            var message = result.ErrorMessage ?? "Valor no válido.";
            var members = result.MemberNames.Any() ? result.MemberNames : [""];

            foreach (var member in members)
            {
                // Mismo estilo que el JSON: "Email" pasa a "email".
                var key = JsonNamingPolicy.CamelCase.ConvertName(member);
                if (!errors.TryGetValue(key, out var messages))
                {
                    messages = [];
                    errors[key] = messages;
                }

                messages.Add(message);
            }
        }

        return errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
    }
}

public static class ValidationFilterExtensions
{
    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
        where TRequest : class =>
        builder.AddEndpointFilter<ValidationFilter<TRequest>>().ProducesValidationProblem();
}
