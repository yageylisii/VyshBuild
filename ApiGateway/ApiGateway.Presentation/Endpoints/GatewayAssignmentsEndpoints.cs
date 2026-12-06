using ApiGateway.Presentation.Rendering;
using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Presentation.Endpoints;

public static class GatewayAssignmentsEndpoints
{
    public static WebApplication MapGatewayAssignmentsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/assignments")
            .WithTags("Задания");

        group.MapGet("/{assignmentId}/reports", async (
                string assignmentId,
                [FromQuery] bool? latestOnly,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var summary = await client.GetAssignmentReportsAsync(
                    assignmentId,
                    latestOnly ?? false,
                    cancellationToken);

                return Results.Ok(summary);
            })
            .Produces<GatewayAssignmentReportsDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetAssignmentReports")
            .WithSummary("Получить сводку и отчёты по заданию в JSON");

        group.MapGet("/{assignmentId}/dashboard", async (
                string assignmentId,
                [FromQuery] bool? latestOnly,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var summary = await client.GetAssignmentReportsAsync(
                    assignmentId,
                    latestOnly ?? false,
                    cancellationToken);

                var html = BuildReportHtmlRenderer.RenderAssignmentDashboard(summary);
                return Results.Content(html, "text/html; charset=utf-8");
            })
            .Produces(StatusCodes.Status200OK, contentType: "text/html")
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetAssignmentDashboard")
            .WithSummary("Показать сводку по заданию для преподавателя в HTML");

        return app;
    }
}
