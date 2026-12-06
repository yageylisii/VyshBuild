using ApiGateway.Presentation.Rendering;
using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ApiGateway.Presentation.Endpoints;

public static class GatewayReportsEndpoints
{
    public static WebApplication MapGatewayReportsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/reports")
            .WithTags("Отчёты");

        group.MapGet("/{id:guid}", async (
                Guid id,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var report = await client.GetReportByIdAsync(id, cancellationToken);
                return report is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Отчёт сборки '{id}' не найден." })
                    : Results.Ok(report);
            })
            .Produces<GatewaySubmissionReportDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetReportById")
            .WithSummary("Получить отчёт о проверке в JSON по идентификатору");

        group.MapGet("/{id:guid}/card", async (
                Guid id,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var report = await client.GetReportByIdAsync(id, cancellationToken);
                if (report is null)
                    return Results.NotFound(new { error = "NotFound", message = $"Отчёт сборки '{id}' не найден." });

                var html = BuildReportHtmlRenderer.RenderBuildCard(report);
                return Results.Content(html, "text/html; charset=utf-8");
            })
            .Produces(StatusCodes.Status200OK, contentType: "text/html")
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetReportCard")
            .WithSummary("Показать карточку отчёта о проверке в HTML");

        return app;
    }
}
