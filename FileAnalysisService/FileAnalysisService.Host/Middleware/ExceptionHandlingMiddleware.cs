using FileAnalysisService.UseCases.Exceptions;

namespace FileAnalysisService.Host.Middleware;

internal sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Validation error while processing {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, "ValidationError", ex.Message);
        }
        catch (ArtifactNotFoundException ex)
        {
            logger.LogWarning(ex, "Artifact not found while processing {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, "ArtifactNotFound", ex.Message);
        }
        catch (ExternalServiceUnavailableException ex)
        {
            logger.LogError(ex, "Downstream service {ServiceName} unavailable", ex.ServiceName);
            await WriteErrorAsync(context, StatusCodes.Status503ServiceUnavailable, "ServiceUnavailable", ex.Message, ex.ServiceName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in FileAnalysisService while processing {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "InternalServerError", "В сервисе анализа произошла внутренняя ошибка.");
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        string error,
        string message,
        string? targetService = null)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new
        {
            error,
            service = "FileAnalysisService",
            targetService,
            message
        });
    }
}
