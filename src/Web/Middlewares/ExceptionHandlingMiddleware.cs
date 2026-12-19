

using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Extensions;

namespace FTI.SQMS.Web.Middlewares;

internal sealed class ExceptionHandlingMiddleware
{
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        ILogger<ExceptionHandlingMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ExceptionBase appException)
        {
            _logger.LogWarning(exception, "Handled application exception occured.");

            var error = Error.Create(
                appException.ErrorType,
                appException.GetType().Name,
                appException.Message,
                appException.Domain);

            var problemDetails = Result.Failure(error)
                .ToProblemDetailsObject(httpContext);

            httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
            httpContext.Response.ContentType = "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            return true;
        }
        else
        {
            _logger.LogError(exception, "Unhandled exception occurred.");

            var error = _environment.IsDevelopment()
                ? SystemError.InternalServerError with { Description = exception.Message }
                : SystemError.InternalServerError;

            var problemDetails = Result.Failure(error)
                .ToProblemDetailsObject(httpContext);

            httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
            httpContext.Response.ContentType = "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            return true;
        }
    }
}