using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Submissions;

public sealed record NewSubmission(
    string StudentName,
    AssignmentId AssignmentId,
    Guid ArtifactId,
    string FileName,
    long FileSizeBytes,
    DateTimeOffset SubmittedAt);

public interface ISubmissionWriter
{
    Task<Submission> SaveAsync(NewSubmission draft, BuildReport report, CancellationToken cancellationToken);
}
