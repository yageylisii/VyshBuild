using FileAnalysisService.Models;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.UseCases.Submissions.ListSubmissions;

public sealed record ListSubmissionsRequest(
    string? AssignmentId = null,
    string? StudentName = null
);

public sealed record ListSubmissionsResponse(
    IReadOnlyList<SubmissionReportDto> Submissions
);

public interface IListSubmissionsRequestHandler
{
    Task<ListSubmissionsResponse> HandleAsync(ListSubmissionsRequest request, CancellationToken cancellationToken = default);
}

internal sealed class ListSubmissionsRequestHandler(IDataContext db) : IListSubmissionsRequestHandler
{
    public async Task<ListSubmissionsResponse> HandleAsync(
        ListSubmissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = db.Submissions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.AssignmentId))
        {
            var assignmentId = new AssignmentId(request.AssignmentId);
            query = query.Where(s => s.AssignmentId == assignmentId);
        }

        if (!string.IsNullOrWhiteSpace(request.StudentName))
        {
            var student = request.StudentName.Trim();
            query = query.Where(s => s.StudentName == student);
        }

        var submissions = await query
            .OrderByDescending(s => s.SubmittedAt)
            .ToListAsync(cancellationToken);

        if (submissions.Count == 0)
            return new ListSubmissionsResponse([]);

        var submissionIds = submissions.Select(s => s.Id).ToList();
        var reportsBySubmissionId = await db.BuildReports
            .Where(r => submissionIds.Contains(r.SubmissionId))
            .ToDictionaryAsync(r => r.SubmissionId, cancellationToken);

        var items = submissions
            .Where(s => reportsBySubmissionId.ContainsKey(s.Id))
            .Select(s => SubmissionReportMapper.ToDto(s, reportsBySubmissionId[s.Id]))
            .ToList();

        return new ListSubmissionsResponse(items);
    }
}
