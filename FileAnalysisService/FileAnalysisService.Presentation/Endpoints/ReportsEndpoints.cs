using FileAnalysisService.UseCases.Submissions;
using FileAnalysisService.UseCases.Submissions.GetReportById;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace FileAnalysisService.Presentation.Endpoints;

public static class ReportsEndpoints
{
    public static WebApplication MapReportsEndpoints(this WebApplication app)
    {
        app.MapGroup("/reports")
            .WithTags("Отчёты")
            .MapGet("/{id:guid}", async (
                Guid id,
                IGetReportByIdRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(new GetReportByIdRequest(id), cancellationToken);
                return response is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Отчёт '{id}' не найден." })
                    : Results.Ok(response);
            })
            .Produces<SubmissionReportDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetReportById")
            .WithSummary("Получить отчёт по идентификатору");

        return app;
    }
}
