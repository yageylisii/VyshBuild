using ApiGateway.Infrastructure.ExternalServices.FileAnalysis;
using ApiGateway.Infrastructure.ExternalServices.FileStoring;
using ApiGateway.UseCases.Clients;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;

namespace ApiGateway.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<FileStoringGatewayOptions>()
            .BindConfiguration("FileStoringApi");

        services.AddOptions<FileAnalysisGatewayOptions>()
            .BindConfiguration("FileAnalysisApi");

        services.AddRefitClient<IFileStoringRefitApi>()
            .ConfigureHttpClient((sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<FileStoringGatewayOptions>>();
                client.BaseAddress = new Uri(opts.Value.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            });

        services.AddHttpClient<IFileStoringGatewayClient, FileStoringGatewayClient>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<FileStoringGatewayOptions>>();
            client.BaseAddress = new Uri(opts.Value.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddRefitClient<IFileAnalysisRefitApi>()
            .ConfigureHttpClient((sp, client) =>
            {
                var opts = sp.GetRequiredService<IOptions<FileAnalysisGatewayOptions>>();
                client.BaseAddress = new Uri(opts.Value.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        services.AddScoped<IFileAnalysisGatewayClient, FileAnalysisGatewayClient>();

        return services;
    }
}
