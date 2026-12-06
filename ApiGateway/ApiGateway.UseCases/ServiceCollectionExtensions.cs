using ApiGateway.UseCases.Health;
using ApiGateway.UseCases.Submissions.ReanalyzeSubmission;
using ApiGateway.UseCases.Submissions.SubmitHomework;
using Microsoft.Extensions.DependencyInjection;

namespace ApiGateway.UseCases;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ISubmitHomeworkRequestHandler, SubmitHomeworkRequestHandler>();
        services.AddScoped<IReanalyzeSubmissionRequestHandler, ReanalyzeSubmissionRequestHandler>();
        services.AddScoped<ICheckSystemHealthRequestHandler, CheckSystemHealthRequestHandler>();

        return services;
    }
}
