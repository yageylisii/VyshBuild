using FileAnalysisService.Models;
using FileAnalysisService.UseCases.Submissions;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.UseCases.Assignments.GetAssignmentReports;

public sealed record GetAssignmentReportsRequest(
    string AssignmentId,
    bool LatestOnly = false
);

public sealed record AssignmentReportItemDto(
    Guid SubmissionId,
    Guid ReportId,
    string StudentName,
    int AttemptNumber,
    Guid ArtifactId,
    string FileName,
    long FileSizeBytes,
    string Status,
    bool IsSuccess,
    string DetectedProjectType,
    string Summary,
    DateTimeOffset SubmittedAt
);

public sealed record GetAssignmentReportsResponse(
    string AssignmentId,
    bool LatestOnly,
    int TotalSubmissions,
    int UniqueStudents,
    int PassedBuilds,
    int FailedBuilds,
    IReadOnlyList<AssignmentReportItemDto> Reports
);

public interface IGetAssignmentReportsRequestHandler
{
    Task<GetAssignmentReportsResponse> HandleAsync(
        GetAssignmentReportsRequest request,
        CancellationToken cancellationToken = default);
}

internal sealed class GetAssignmentReportsRequestHandler(IDataContext db) : IGetAssignmentReportsRequestHandler
{
    public async Task<GetAssignmentReportsResponse> HandleAsync(
        GetAssignmentReportsRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignmentId = new AssignmentId(request.AssignmentId);

        var submissions = await db.Submissions
            .Where(s => s.AssignmentId == assignmentId)
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync(cancellationToken);

        if (request.LatestOnly)
        {
            submissions = submissions
                .GroupBy(s => s.StudentName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(s => s.AttemptNumber)
                    .ThenByDescending(s => s.SubmittedAt)
                    .ThenByDescending(s => s.Id)
                    .First())
                .OrderByDescending(s => s.SubmittedAt)
                .ToList();
        }

        var submissionIds = submissions.Select(s => s.Id).ToList();
        var reportsBySubmissionId = submissionIds.Count == 0
            ? new Dictionary<Guid, BuildReport>()
            : await db.BuildReports
                .Where(r => submissionIds.Contains(r.SubmissionId))
                .ToDictionaryAsync(r => r.SubmissionId, cancellationToken);

        var items = submissions
            .Where(s => reportsBySubmissionId.ContainsKey(s.Id))
            .Select(s =>
            {
                var r = reportsBySubmissionId[s.Id];
                return new AssignmentReportItemDto(
                    SubmissionId: s.Id,
                    ReportId: r.Id,
                    StudentName: s.StudentName,
                    AttemptNumber: s.AttemptNumber,
                    ArtifactId: s.ArtifactId,
                    FileName: s.FileName,
                    FileSizeBytes: s.FileSizeBytes,
                    Status: r.Status.ToString(),
                    IsSuccess: r.IsSuccess,
                    DetectedProjectType: r.DetectedProjectType,
                    Summary: r.Summary,
                    SubmittedAt: s.SubmittedAt);
            })
            .ToList();

        var uniqueStudents = items
            .Select(i => i.StudentName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var passedCount = items.Count(i => i.IsSuccess);
        var failedCount = items.Count - passedCount;

        return new GetAssignmentReportsResponse(
            AssignmentId: assignmentId.Value,
            LatestOnly: request.LatestOnly,
            TotalSubmissions: items.Count,
            UniqueStudents: uniqueStudents,
            PassedBuilds: passedCount,
            FailedBuilds: failedCount,
            Reports: items);
    }
}
