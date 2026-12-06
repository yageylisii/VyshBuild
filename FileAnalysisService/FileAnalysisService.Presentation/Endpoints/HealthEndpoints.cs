using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FileAnalysisService.Presentation.Endpoints;

public static class HealthEndpoints
{
    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", (TimeProvider timeProvider) => Results.Ok(new
            {
                status = "Healthy",
                service = "FileAnalysisService",
                timestamp = timeProvider.GetUtcNow()
            }))
            .WithTags("Состояние сервиса")
            .WithName("GetFileAnalysisHealth")
            .WithSummary("Проверить доступность сервиса анализа");

        return app;
    }
}
