using FileStoringService.Infrastructure.Data;
using FileStoringService.Infrastructure.Storage;
using FileStoringService.UseCases;
using FileStoringService.UseCases.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStoringService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<FileStoringDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<IDataContext>(sp => sp.GetRequiredService<FileStoringDbContext>());
        services.AddHostedService<MigrationRunner>();

        services.AddOptions<FileStorageOptions>()
            .BindConfiguration("FileStorage");

        services.AddScoped<IFileBinaryStorage, LocalFileBinaryStorage>();

        return services;
    }
}
