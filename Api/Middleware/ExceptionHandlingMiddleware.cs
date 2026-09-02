using System.Text.Json;
using DID.Application.Exceptions;

namespace DID.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request failure. CorrelationId={CorrelationId}", context.Items["X-Correlation-ID"]);
            await WriteErrorAsync(context, exception);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, Exception exception)
    {
        var (status, title, detail, errors) = exception switch
        {
            ValidationException validation => (StatusCodes.Status400BadRequest, "Validation failed", validation.Message, validation.Errors),
            AuthenticationException => (StatusCodes.Status401Unauthorized, "Authentication failed", exception.Message, (IReadOnlyCollection<string>?)null),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", exception.Message, (IReadOnlyCollection<string>?)null),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found", exception.Message, (IReadOnlyCollection<string>?)null),
            BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Business rule failed", exception.Message, (IReadOnlyCollection<string>?)null),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred.", (IReadOnlyCollection<string>?)null)
        };

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(context.Response.Body, new { type = $"https://httpstatuses.com/{status}", title, status, detail, errors });
    }
}
