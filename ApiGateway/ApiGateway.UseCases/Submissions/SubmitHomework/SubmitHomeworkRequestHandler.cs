using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Exceptions;

namespace ApiGateway.UseCases.Submissions.SubmitHomework;

public sealed record SubmitHomeworkRequest(
    string StudentName,
    string AssignmentId,
    Stream FileContent,
    string FileName,
    string ContentType
);

public sealed record SubmitHomeworkResponse(
    GatewaySubmissionReportDto Submission,
    string ReportCardUrl,
    string DownloadArtifactUrl
);

public interface ISubmitHomeworkRequestHandler
{
    Task<SubmitHomeworkResponse> HandleAsync(SubmitHomeworkRequest request, CancellationToken cancellationToken = default);
}

internal sealed class SubmitHomeworkRequestHandler(
    IFileStoringGatewayClient fileStoringClient,
    IFileAnalysisGatewayClient fileAnalysisClient) : ISubmitHomeworkRequestHandler
{
    public async Task<SubmitHomeworkResponse> HandleAsync(
        SubmitHomeworkRequest request,
        CancellationToken cancellationToken = default)
    {
        var (studentName, assignmentId) = SubmissionInput.Validate(request.StudentName, request.AssignmentId);

        if (string.IsNullOrWhiteSpace(request.FileName))
            throw new ArgumentException("Имя загружаемого файла не может быть пустым.", nameof(request));

        // сначала сохраняем файл в сервисе хранения
        var storedArtifact = await fileStoringClient.UploadFileAsync(
            request.FileContent,
            request.FileName,
            request.ContentType,
            cancellationToken);

        // затем запускаем проверку в сервисе анализа
        GatewaySubmissionReportDto report;
        try
        {
            report = await fileAnalysisClient.AnalyzeSubmissionAsync(
                studentName,
                assignmentId,
                storedArtifact.ArtifactId,
                cancellationToken);
        }
        catch (DownstreamServiceUnavailableException ex)
        {
            throw new DownstreamServiceUnavailableException(
                targetService: ex.TargetService,
                message: $"Файл успешно сохранён в хранилище (artifactId: {storedArtifact.ArtifactId}), однако сервис проверки сборки ({ex.TargetService}) временно недоступен. Повторить проверку без повторной загрузки файла можно через POST /submissions/reanalyze.",
                savedArtifactId: storedArtifact.ArtifactId,
                innerException: ex);
        }

        return new SubmitHomeworkResponse(
            Submission: report,
            ReportCardUrl: $"/reports/{report.ReportId}/card",
            DownloadArtifactUrl: $"/files/{report.ArtifactId}/download");
    }
}
