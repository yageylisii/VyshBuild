using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases;

public interface IDataContext
{
    IQueryable<Submission> Submissions { get; }
    IQueryable<BuildReport> BuildReports { get; }
}
