using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Submissions;

public sealed record BuildCheckItemDto(
    string RuleCode,
    string RuleName,
    bool Passed,
    string Severity,
    string Message
);

public sealed record SubmissionReportDto(
    Guid SubmissionId,
    Guid ReportId,
    string StudentName,
    string AssignmentId,
    int AttemptNumber,
    Guid ArtifactId,
    string FileName,
    long FileSizeBytes,
    DateTimeOffset SubmittedAt,
    string Status,
    bool IsSuccess,
    string DetectedProjectType,
    string Summary,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<BuildCheckItemDto> Checks
);

internal static class SubmissionReportMapper
{
    public static SubmissionReportDto ToDto(Submission submission, BuildReport report)
    {
        var checks = report.Checks
            .Select(c => new BuildCheckItemDto(
                c.RuleCode,
                c.RuleName,
                c.Passed,
                c.Severity.ToString(),
                c.Message))
            .ToList();

        return new SubmissionReportDto(
            SubmissionId: submission.Id,
            ReportId: report.Id,
            StudentName: submission.StudentName,
            AssignmentId: submission.AssignmentId.Value,
            AttemptNumber: submission.AttemptNumber,
            ArtifactId: submission.ArtifactId,
            FileName: submission.FileName,
            FileSizeBytes: submission.FileSizeBytes,
            SubmittedAt: submission.SubmittedAt,
            Status: report.Status.ToString(),
            IsSuccess: report.IsSuccess,
            DetectedProjectType: report.DetectedProjectType,
            Summary: report.Summary,
            AnalyzedAt: report.AnalyzedAt,
            Checks: checks);
    }
}
