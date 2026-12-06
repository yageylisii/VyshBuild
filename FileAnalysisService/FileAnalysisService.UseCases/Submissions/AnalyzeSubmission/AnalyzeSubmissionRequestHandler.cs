using FileAnalysisService.Models;
using FileAnalysisService.UseCases.Analysis;
using FileAnalysisService.UseCases.Exceptions;
using FileAnalysisService.UseCases.ExternalServices;

namespace FileAnalysisService.UseCases.Submissions.AnalyzeSubmission;

public sealed record AnalyzeSubmissionRequest(
    string StudentName,
    string AssignmentId,
    Guid ArtifactId
);

public interface IAnalyzeSubmissionRequestHandler
{
    Task<SubmissionReportDto> HandleAsync(AnalyzeSubmissionRequest request, CancellationToken cancellationToken = default);
}

internal sealed class AnalyzeSubmissionRequestHandler(
    ISubmissionWriter submissionWriter,
    IArtifactStorageClient artifactStorageClient,
    IBuildAnalyzer buildAnalyzer,
    TimeProvider timeProvider) : IAnalyzeSubmissionRequestHandler
{
    public async Task<SubmissionReportDto> HandleAsync(
        AnalyzeSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignmentId = new AssignmentId(request.AssignmentId);
        var studentName = Submission.NormalizeStudentName(request.StudentName);

        var artifact = await artifactStorageClient.GetArtifactAsync(request.ArtifactId, cancellationToken);
        if (artifact is null)
            throw new ArtifactNotFoundException(request.ArtifactId);

        var now = timeProvider.GetUtcNow();
        var analysisOutcome = buildAnalyzer.Analyze(artifact.FileName, artifact.SizeBytes, artifact.Content);
        var report = new BuildReport(
            id: Guid.NewGuid(),
            submissionId: Guid.NewGuid(),
            detectedProjectType: analysisOutcome.DetectedProjectType,
            checks: analysisOutcome.Checks,
            analyzedAt: now);

        var draft = new NewSubmission(studentName, assignmentId, artifact.ArtifactId, artifact.FileName, artifact.SizeBytes, now);
        var submission = await submissionWriter.SaveAsync(draft, report, cancellationToken);

        return SubmissionReportMapper.ToDto(submission, report);
    }
}
