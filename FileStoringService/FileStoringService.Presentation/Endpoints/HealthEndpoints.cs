using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FileStoringService.Presentation.Endpoints;

public static class HealthEndpoints
{
    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", (TimeProvider timeProvider) => Results.Ok(new
            {
                status = "Healthy",
                service = "FileStoringService",
                timestamp = timeProvider.GetUtcNow()
            }))
            .WithTags("Состояние сервиса")
            .WithName("GetFileStoringHealth")
            .WithSummary("Проверить доступность сервиса хранения файлов");

        return app;
    }
}
