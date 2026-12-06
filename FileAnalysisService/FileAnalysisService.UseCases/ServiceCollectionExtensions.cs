using FileAnalysisService.UseCases.Analysis;
using FileAnalysisService.UseCases.Analysis.Rules;
using FileAnalysisService.UseCases.Assignments.GetAssignmentReports;
using FileAnalysisService.UseCases.Submissions.AnalyzeSubmission;
using FileAnalysisService.UseCases.Submissions.GetReportById;
using FileAnalysisService.UseCases.Submissions.GetSubmissionReport;
using FileAnalysisService.UseCases.Submissions.ListSubmissions;
using Microsoft.Extensions.DependencyInjection;

namespace FileAnalysisService.UseCases;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        // правила проверки добавляются через внедрение зависимостей
        services.AddScoped<IArtifactInspector, ArtifactInspector>();
        services.AddScoped<IBuildCheckRule, NonEmptyArtifactRule>();
        services.AddScoped<IBuildCheckRule, NotOnlyDocumentationRule>();
        services.AddScoped<IBuildCheckRule, SourceCodePresenceRule>();
        services.AddScoped<IBuildCheckRule, ProjectEntryPointRule>();
        services.AddScoped<IBuildCheckRule, CleanWorkspaceRule>();
        services.AddScoped<IBuildAnalyzer, HeuristicBuildAnalyzer>();

        // обработчики запросов
        services.AddScoped<IAnalyzeSubmissionRequestHandler, AnalyzeSubmissionRequestHandler>();
        services.AddScoped<IGetSubmissionReportRequestHandler, GetSubmissionReportRequestHandler>();
        services.AddScoped<IGetReportByIdRequestHandler, GetReportByIdRequestHandler>();
        services.AddScoped<IListSubmissionsRequestHandler, ListSubmissionsRequestHandler>();
        services.AddScoped<IGetAssignmentReportsRequestHandler, GetAssignmentReportsRequestHandler>();

        return services;
    }
}
