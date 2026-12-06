using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.UseCases.Submissions.GetSubmissionReport;

public sealed record GetSubmissionReportRequest(Guid SubmissionId);

public interface IGetSubmissionReportRequestHandler
{
    Task<SubmissionReportDto?> HandleAsync(GetSubmissionReportRequest request, CancellationToken cancellationToken = default);
}

internal sealed class GetSubmissionReportRequestHandler(IDataContext db) : IGetSubmissionReportRequestHandler
{
    public async Task<SubmissionReportDto?> HandleAsync(
        GetSubmissionReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var submission = await db.Submissions
            .SingleOrDefaultAsync(s => s.Id == request.SubmissionId, cancellationToken);
        if (submission is null)
            return null;

        var report = await db.BuildReports
            .SingleOrDefaultAsync(r => r.SubmissionId == submission.Id, cancellationToken);
        if (report is null)
            return null;

        return SubmissionReportMapper.ToDto(submission, report);
    }
}
