using ApiGateway.UseCases.Exceptions;

namespace ApiGateway.Host.Middleware;

internal sealed class GatewayExceptionMiddleware(
    RequestDelegate next,
    ILogger<GatewayExceptionMiddleware> logger,
    TimeProvider timeProvider)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Validation error at API Gateway for {Path}", context.Request.Path);
            await WriteJsonErrorAsync(context, StatusCodes.Status400BadRequest, new
            {
                error = "ValidationError",
                message = ex.Message,
                timestamp = timeProvider.GetUtcNow()
            });
        }
        catch (DownstreamBadRequestException ex)
        {
            logger.LogWarning(ex, "Downstream validation error from {TargetService}", ex.TargetService);
            await WriteJsonErrorAsync(context, StatusCodes.Status400BadRequest, new
            {
                error = "BadRequest",
                targetService = ex.TargetService,
                message = ex.Message,
                timestamp = timeProvider.GetUtcNow()
            });
        }
        catch (DownstreamNotFoundException ex)
        {
            logger.LogWarning(ex, "Downstream resource not found in {TargetService}", ex.TargetService);
            await WriteJsonErrorAsync(context, StatusCodes.Status404NotFound, new
            {
                error = "NotFound",
                targetService = ex.TargetService,
                message = ex.Message,
                timestamp = timeProvider.GetUtcNow()
            });
        }
        catch (DownstreamServiceUnavailableException ex)
        {
            logger.LogError(ex, "Downstream service {TargetService} is unavailable", ex.TargetService);
            await WriteJsonErrorAsync(context, StatusCodes.Status503ServiceUnavailable, new
            {
                error = "ServiceUnavailable",
                targetService = ex.TargetService,
                savedArtifactId = ex.SavedArtifactId,
                message = ex.Message,
                timestamp = timeProvider.GetUtcNow()
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error in API Gateway while handling {Path}", context.Request.Path);
            await WriteJsonErrorAsync(context, StatusCodes.Status500InternalServerError, new
            {
                error = "GatewayInternalError",
                message = "Внутренняя ошибка API Gateway при обработке запроса.",
                timestamp = timeProvider.GetUtcNow()
            });
        }
    }

    private static async Task WriteJsonErrorAsync(HttpContext context, int statusCode, object payload)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(payload);
    }
}
