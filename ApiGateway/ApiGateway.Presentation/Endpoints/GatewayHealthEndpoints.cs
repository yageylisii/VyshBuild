using ApiGateway.UseCases.Health;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ApiGateway.Presentation.Endpoints;

public static class GatewayHealthEndpoints
{
    public static WebApplication MapGatewayHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", async (
                ICheckSystemHealthRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var health = await handler.HandleAsync(cancellationToken);
                return Results.Ok(health);
            })
            .Produces<SystemHealthResponse>(StatusCodes.Status200OK)
            .WithTags("Состояние системы")
            .WithName("GetSystemHealth")
            .WithSummary("Проверить доступность шлюза и внутренних сервисов");

        return app;
    }
}
