using Microsoft.AspNetCore.WebUtilities;
using BookingService.Exceptions;

namespace BookingService.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {

        }
        catch (AppException ex)
        {
            _logger.LogWarning("Request {Method} {Path} rejected: {StatusCode} {Code} - {Message}",
                context.Request.Method, context.Request.Path, ex.StatusCode, ex.Code, ex.Message);
            await WriteProblemAsync(context, ex.StatusCode, ex.Code, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "InternalServerError",
                "An unexpected error occurred. Please try again later.");
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, int statusCode, string code, string detail)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.io/{statusCode}",
            ["title"] = ReasonPhrases.GetReasonPhrase(statusCode),
            ["status"] = statusCode,
            ["detail"] = detail,
            ["code"] = code,
            ["traceId"] = context.TraceIdentifier
        };

        await context.Response.WriteAsJsonAsync(problem);
    }
}
