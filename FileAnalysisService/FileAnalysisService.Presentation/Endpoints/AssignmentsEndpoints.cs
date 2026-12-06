using FileAnalysisService.UseCases.Assignments.GetAssignmentReports;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FileAnalysisService.Presentation.Endpoints;

public static class AssignmentsEndpoints
{
    public static WebApplication MapAssignmentsEndpoints(this WebApplication app)
    {
        app.MapGroup("/assignments")
            .WithTags("Задания")
            .MapGet("/{assignmentId}/reports", async (
                string assignmentId,
                [FromQuery] bool? latestOnly,
                IGetAssignmentReportsRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(
                    new GetAssignmentReportsRequest(assignmentId, latestOnly ?? false),
                    cancellationToken);

                return Results.Ok(response);
            })
            .Produces<GetAssignmentReportsResponse>(StatusCodes.Status200OK)
            .WithName("GetAssignmentReports")
            .WithSummary("Получить сводку отчётов по заданию")
            .WithDescription("Возвращает статусы проверок и общую статистику по сдачам студентов");

        return app;
    }
}
