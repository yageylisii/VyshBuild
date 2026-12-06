using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;

namespace ApiGateway.UseCases.Health;

public sealed record SystemHealthResponse(
    string GatewayStatus,
    DateTimeOffset Timestamp,
    IReadOnlyList<ServiceHealthStatusDto> Services
);

public interface ICheckSystemHealthRequestHandler
{
    Task<SystemHealthResponse> HandleAsync(CancellationToken cancellationToken = default);
}

internal sealed class CheckSystemHealthRequestHandler(
    IFileStoringGatewayClient fileStoringClient,
    IFileAnalysisGatewayClient fileAnalysisClient,
    TimeProvider timeProvider) : ICheckSystemHealthRequestHandler
{
    public async Task<SystemHealthResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var storeTask = fileStoringClient.CheckHealthAsync(cancellationToken);
        var analyzeTask = fileAnalysisClient.CheckHealthAsync(cancellationToken);

        await Task.WhenAll(storeTask, analyzeTask);

        var statuses = new[] { storeTask.Result, analyzeTask.Result };
        var allHealthy = statuses.All(s => s.IsAvailable);

        return new SystemHealthResponse(
            GatewayStatus: allHealthy ? "Healthy" : "Degraded",
            Timestamp: timeProvider.GetUtcNow(),
            Services: statuses);
    }
}
