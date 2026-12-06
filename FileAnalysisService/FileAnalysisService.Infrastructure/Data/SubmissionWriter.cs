using System.Data;
using FileAnalysisService.Models;
using FileAnalysisService.UseCases.Submissions;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Infrastructure.Data;

internal sealed class SubmissionWriter(FileAnalysisDbContext db) : ISubmissionWriter
{
    public async Task<Submission> SaveAsync(
        NewSubmission draft,
        BuildReport report,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        // блокировка сохраняет порядок попыток даже при нескольких экземплярах сервиса
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({draft.AssignmentId.Value}, 0))",
            cancellationToken);

        var attempts = await db.Set<Submission>()
            .Where(s => s.AssignmentId == draft.AssignmentId)
            .Select(s => new { s.StudentName, s.AttemptNumber })
            .ToListAsync(cancellationToken);

        var lastAttempt = attempts
            .Where(s => StringComparer.OrdinalIgnoreCase.Equals(s.StudentName, draft.StudentName))
            .Select(s => s.AttemptNumber)
            .DefaultIfEmpty(0)
            .Max();

        var submission = new Submission(
            report.SubmissionId,
            draft.StudentName,
            draft.AssignmentId,
            draft.ArtifactId,
            draft.FileName,
            draft.FileSizeBytes,
            lastAttempt + 1,
            draft.SubmittedAt);

        db.Add(submission);
        db.Add(report);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return submission;
    }
}
