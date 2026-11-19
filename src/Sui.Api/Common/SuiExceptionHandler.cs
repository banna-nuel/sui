using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sui.Shared.Errors;

namespace Sui.Api.Common;

/// <summary>
/// Convierte cualquier excepción en una respuesta ProblemDetails uniforme.
/// Los errores esperados (<see cref="SuiException"/>) devuelven su código y su mensaje.
/// Los inesperados devuelven un 500 genérico y se registran en el log, sin datos de la petición.
/// </summary>
public sealed class SuiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<SuiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception is SuiException known
            ? FromKnownError(httpContext, known)
            : FromUnexpectedError(exception);

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails FromKnownError(HttpContext httpContext, SuiException error)
    {
        if (error.RetryAfter is { } retryAfter)
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        return new ProblemDetails
        {
            Status = error.StatusCode,
            Title = error.Title,
            Extensions = { ["code"] = error.Code },
        };
    }

    private ProblemDetails FromUnexpectedError(Exception exception)
    {
        logger.LogError(exception, "Error no controlado.");

        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Ocurrió un error inesperado.",
            Extensions = { ["code"] = ErrorCodes.Unexpected },
        };
    }
}
