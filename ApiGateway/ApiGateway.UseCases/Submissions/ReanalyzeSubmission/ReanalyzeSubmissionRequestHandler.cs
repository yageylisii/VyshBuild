using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Submissions.SubmitHomework;

namespace ApiGateway.UseCases.Submissions.ReanalyzeSubmission;

public sealed record ReanalyzeSubmissionRequest(
    string StudentName,
    string AssignmentId,
    Guid ArtifactId
);

public interface IReanalyzeSubmissionRequestHandler
{
    Task<SubmitHomeworkResponse> HandleAsync(ReanalyzeSubmissionRequest request, CancellationToken cancellationToken = default);
}

internal sealed class ReanalyzeSubmissionRequestHandler(
    IFileAnalysisGatewayClient fileAnalysisClient) : IReanalyzeSubmissionRequestHandler
{
    public async Task<SubmitHomeworkResponse> HandleAsync(
        ReanalyzeSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var (studentName, assignmentId) = SubmissionInput.Validate(request.StudentName, request.AssignmentId);

        if (request.ArtifactId == Guid.Empty)
            throw new ArgumentException("Поле 'artifactId' некорректно.", nameof(request));

        var report = await fileAnalysisClient.AnalyzeSubmissionAsync(
            studentName,
            assignmentId,
            request.ArtifactId,
            cancellationToken);

        return new SubmitHomeworkResponse(
            Submission: report,
            ReportCardUrl: $"/reports/{report.ReportId}/card",
            DownloadArtifactUrl: $"/files/{report.ArtifactId}/download");
    }
}
