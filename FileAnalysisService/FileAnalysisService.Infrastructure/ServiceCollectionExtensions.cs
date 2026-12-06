using FileAnalysisService.Infrastructure.Data;
using FileAnalysisService.Infrastructure.ExternalServices.FileStoring;
using FileAnalysisService.UseCases;
using FileAnalysisService.UseCases.ExternalServices;
using FileAnalysisService.UseCases.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;

namespace FileAnalysisService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<FileAnalysisDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<IDataContext>(sp => sp.GetRequiredService<FileAnalysisDbContext>());
        services.AddScoped<ISubmissionWriter, SubmissionWriter>();
        services.AddHostedService<MigrationRunner>();

        services.AddOptions<FileStoringApiOptions>()
            .BindConfiguration("FileStoringApi");

        services.AddRefitClient<IFileStoringServiceApi>()
            .ConfigureHttpClient((serviceProvider, client) =>
            {
                var clientOptions = serviceProvider.GetRequiredService<IOptions<FileStoringApiOptions>>();
                client.BaseAddress = new Uri(clientOptions.Value.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            });

        services.AddScoped<IArtifactStorageClient, FileStoringServiceClient>();

        return services;
    }
}
