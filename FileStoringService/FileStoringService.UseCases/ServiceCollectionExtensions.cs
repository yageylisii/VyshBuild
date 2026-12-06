using FileStoringService.UseCases.Files.DownloadFile;
using FileStoringService.UseCases.Files.GetFileMetadata;
using FileStoringService.UseCases.Files.UploadFile;
using Microsoft.Extensions.DependencyInjection;

namespace FileStoringService.UseCases;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<IUploadFileRequestHandler, UploadFileRequestHandler>();
        services.AddScoped<IGetFileMetadataRequestHandler, GetFileMetadataRequestHandler>();
        services.AddScoped<IDownloadFileRequestHandler, DownloadFileRequestHandler>();

        return services;
    }
}
