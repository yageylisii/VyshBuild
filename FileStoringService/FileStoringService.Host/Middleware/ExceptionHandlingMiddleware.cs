namespace FileStoringService.Host.Middleware;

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
            logger.LogWarning(ex, "Validation error while processing request {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, "ValidationError", ex.Message);
        }
        catch (FileNotFoundException ex)
        {
            logger.LogWarning(ex, "File not found while processing request {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, "NotFound", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in FileStoringService while processing {Path}", context.Request.Path);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "InternalServerError", "В сервисе хранения произошла внутренняя ошибка.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string error, string message)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new
        {
            error,
            service = "FileStoringService",
            message
        });
    }
}
