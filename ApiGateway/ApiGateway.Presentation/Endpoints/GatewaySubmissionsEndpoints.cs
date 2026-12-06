using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Submissions.ReanalyzeSubmission;
using ApiGateway.UseCases.Submissions.SubmitHomework;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace ApiGateway.Presentation.Endpoints;

public static class GatewaySubmissionsEndpoints
{
    public static WebApplication MapGatewaySubmissionsEndpoints(this WebApplication app)
    {
        app.MapGroup("/submissions")
            .WithTags("Сдачи")
            .MapSubmitHomework()
            .MapReanalyzeSubmission()
            .MapListSubmissions()
            .MapGetSubmissionById();

        return app;
    }

    private static RouteGroupBuilder MapSubmitHomework(this RouteGroupBuilder group)
    {
        group.MapPost("", async (
                [FromForm] string studentName,
                [FromForm] string assignmentId,
                IFormFile? file,
                ISubmitHomeworkRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                if (file is null)
                {
                    return Results.BadRequest(new
                    {
                        error = "ValidationError",
                        message = "Необходимо приложить файл работы в поле 'file'."
                    });
                }

                await using var stream = file.OpenReadStream();
                var response = await handler.HandleAsync(
                    new SubmitHomeworkRequest(
                        StudentName: studentName,
                        AssignmentId: assignmentId,
                        FileContent: stream,
                        FileName: file.FileName,
                        ContentType: file.ContentType),
                    cancellationToken);

                return Results.Created($"/submissions/{response.Submission.SubmissionId}", response);
            })
            .DisableAntiforgery()
            .Produces<SubmitHomeworkResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("SubmitHomework")
            .WithSummary("Отправить работу на проверку")
            .WithDescription("Сохраняет файл работы и сразу запускает проверку структуры проекта");

        return group;
    }

    private static RouteGroupBuilder MapReanalyzeSubmission(this RouteGroupBuilder group)
    {
        group.MapPost("/reanalyze", async (
                ReanalyzeSubmissionRequest request,
                IReanalyzeSubmissionRequestHandler handler,
                CancellationToken cancellationToken) =>
            {
                var response = await handler.HandleAsync(request, cancellationToken);
                return Results.Created($"/submissions/{response.Submission.SubmissionId}", response);
            })
            .Produces<SubmitHomeworkResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("ReanalyzeSubmission")
            .WithSummary("Повторить проверку уже загруженного файла");

        return group;
    }

    private static RouteGroupBuilder MapListSubmissions(this RouteGroupBuilder group)
    {
        group.MapGet("", async (
                [FromQuery] string? assignmentId,
                [FromQuery] string? studentName,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var result = await client.ListSubmissionsAsync(assignmentId, studentName, cancellationToken);
                return Results.Ok(result);
            })
            .Produces<GatewaySubmissionListDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayListSubmissions")
            .WithSummary("Получить список сдач домашних работ");

        return group;
    }

    private static RouteGroupBuilder MapGetSubmissionById(this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", async (
                Guid id,
                IFileAnalysisGatewayClient client,
                CancellationToken cancellationToken) =>
            {
                var result = await client.GetSubmissionByIdAsync(id, cancellationToken);
                return result is null
                    ? Results.NotFound(new { error = "NotFound", message = $"Сдача '{id}' не найдена." })
                    : Results.Ok(result);
            })
            .Produces<GatewaySubmissionReportDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .WithName("GatewayGetSubmissionById")
            .WithSummary("Получить сведения о сдаче и отчёт по её идентификатору");

        return group;
    }
}
