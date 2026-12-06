using FileAnalysisService.UseCases.Submissions;
using FileAnalysisService.UseCases.Submissions.AnalyzeSubmission;
using FileAnalysisService.UseCases.Submissions.GetSubmissionReport;
using FileAnalysisService.UseCases.Submissions.ListSubmissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace FileAnalysisService.Presentation.Endpoints;

public static class SubmissionsEndpoints
{
    public static WebApplication MapSubmissionsEndpoints(this WebApplication app)
    {
        app.MapGroup("/submissions")
            .WithTags("Сдачи")
            .MapAnalyzeSubmission()
            .MapListSubmissions()
            .MapGetSubmissionById();

        return app;
    }

    private static RouteGroupBuilder MapAnalyzeSubmission(this RouteGroupBuilder group)
    {
        group.MapPost("/analyze", async (
                AnalyzeSubmissionRequest request,
                IAnalyzeSubmissionRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(request, cancellationToken);
                return Results.Created($"/submissions/{response.SubmissionId}", response);
            })
            .Produces<SubmissionReportDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("AnalyzeSubmission")
            .WithSummary("Зарегистрировать сдачу и проверить структуру проекта")
            .WithDescription("Загружает сохранённый файл, применяет правила проверки и сохраняет отчёт");

        return group;
    }

    private static RouteGroupBuilder MapListSubmissions(this RouteGroupBuilder group)
    {
        group.MapGet("", async (
                [FromQuery] string? assignmentId,
                [FromQuery] string? studentName,
                IListSubmissionsRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(new ListSubmissionsRequest(assignmentId, studentName), cancellationToken);
                return Results.Ok(response);
            })
            .Produces<ListSubmissionsResponse>(StatusCodes.Status200OK)
            .WithName("ListSubmissions")
            .WithSummary("Получить список сдач и отчётов")
            .WithDescription("Поддерживает фильтрацию по заданию и имени студента");

        return group;
    }

    private static RouteGroupBuilder MapGetSubmissionById(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async (
                Guid id,
                IGetSubmissionReportRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(new GetSubmissionReportRequest(id), cancellationToken);
                return response is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Сдача '{id}' не найдена." })
                    : Results.Ok(response);
            })
            .Produces<SubmissionReportDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetSubmissionById")
            .WithSummary("Получить сдачу и отчёт по её идентификатору");

        return group;
    }
}
