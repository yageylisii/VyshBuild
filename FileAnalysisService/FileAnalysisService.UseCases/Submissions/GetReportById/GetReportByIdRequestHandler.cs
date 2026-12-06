using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.UseCases.Submissions.GetReportById;

public sealed record GetReportByIdRequest(Guid ReportId);

public interface IGetReportByIdRequestHandler
{
    Task<SubmissionReportDto?> HandleAsync(GetReportByIdRequest request, CancellationToken cancellationToken = default);
}

internal sealed class GetReportByIdRequestHandler(IDataContext db) : IGetReportByIdRequestHandler
{
    public async Task<SubmissionReportDto?> HandleAsync(
        GetReportByIdRequest request,
        CancellationToken cancellationToken = default)
    {
        var report = await db.BuildReports
            .SingleOrDefaultAsync(r => r.Id == request.ReportId, cancellationToken);
        if (report is null)
            return null;

        var submission = await db.Submissions
            .SingleOrDefaultAsync(s => s.Id == report.SubmissionId, cancellationToken);
        if (submission is null)
            return null;

        return SubmissionReportMapper.ToDto(submission, report);
    }
}
