using System.Net;
using System.Text.Json;
using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Exceptions;
using Refit;

namespace ApiGateway.Infrastructure.ExternalServices.FileAnalysis;

internal sealed class FileAnalysisGatewayOptions
{
    public required string BaseUrl { get; set; }
}

internal sealed record AnalyzeSubmissionApiRequest(
    string StudentName,
    string AssignmentId,
    Guid ArtifactId
);

internal interface IFileAnalysisRefitApi
{
    [Post("/submissions/analyze")]
    Task<ApiResponse<GatewaySubmissionReportDto>> AnalyzeSubmissionAsync(
        [Body] AnalyzeSubmissionApiRequest request,
        CancellationToken cancellationToken = default);

    [Get("/submissions")]
    Task<ApiResponse<GatewaySubmissionListDto>> ListSubmissionsAsync(
        [Query] string? assignmentId,
        [Query] string? studentName,
        CancellationToken cancellationToken = default);

    [Get("/submissions/{id}")]
    Task<ApiResponse<GatewaySubmissionReportDto>> GetSubmissionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Get("/reports/{id}")]
    Task<ApiResponse<GatewaySubmissionReportDto>> GetReportByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Get("/assignments/{assignmentId}/reports")]
    Task<ApiResponse<GatewayAssignmentReportsDto>> GetAssignmentReportsAsync(
        string assignmentId,
        [Query] bool latestOnly,
        CancellationToken cancellationToken = default);

    [Get("/health")]
    Task<HttpResponseMessage> CheckHealthAsync(CancellationToken cancellationToken = default);
}

internal sealed class FileAnalysisGatewayClient(IFileAnalysisRefitApi api) : IFileAnalysisGatewayClient
{
    private const string ServiceName = "FileAnalysisService";

    public async Task<GatewaySubmissionReportDto> AnalyzeSubmissionAsync(
        string studentName,
        string assignmentId,
        Guid artifactId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.AnalyzeSubmissionAsync(
                new AnalyzeSubmissionApiRequest(studentName, assignmentId, artifactId),
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                throw new DownstreamBadRequestException(
                    ServiceName,
                    ExtractErrorMessage(response.Error?.Content) ?? "Некорректные данные для анализа сдачи.");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new DownstreamNotFoundException(
                    ServiceName,
                    ExtractErrorMessage(response.Error?.Content) ?? $"Артефакт '{artifactId}' не найден для анализа.");
            }

            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                throw new DownstreamServiceUnavailableException(
                    ExtractTargetService(response.Error?.Content) ?? "FileStoringService",
                    ExtractErrorMessage(response.Error?.Content) ?? "Зависимый сервис недоступен во время анализа работы.");
            }

            if ((int)response.StatusCode >= 500 || !response.IsSuccessStatusCode || response.Content is null)
            {
                throw new DownstreamServiceUnavailableException(
                    ServiceName,
                    $"Сервис анализа сборки (File Analysis Service) вернул ошибку HTTP {(int)response.StatusCode}.");
            }

            return response.Content;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DownstreamServiceUnavailableException(
                ServiceName,
                "Сервис анализа сборки (File Analysis Service) временно недоступен.",
                innerException: ex);
        }
    }

    public async Task<GatewaySubmissionListDto> ListSubmissionsAsync(
        string? assignmentId,
        string? studentName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.ListSubmissionsAsync(assignmentId, studentName, cancellationToken);
            EnsureSuccessOrThrow(response);
            return response.Content!;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw Unavailable(ex);
        }
    }

    public async Task<GatewaySubmissionReportDto?> GetSubmissionByIdAsync(
        Guid submissionId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.GetSubmissionByIdAsync(submissionId, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            EnsureSuccessOrThrow(response);
            return response.Content;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw Unavailable(ex);
        }
    }

    public async Task<GatewaySubmissionReportDto?> GetReportByIdAsync(
        Guid reportId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.GetReportByIdAsync(reportId, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            EnsureSuccessOrThrow(response);
            return response.Content;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw Unavailable(ex);
        }
    }

    public async Task<GatewayAssignmentReportsDto> GetAssignmentReportsAsync(
        string assignmentId,
        bool latestOnly,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.GetAssignmentReportsAsync(assignmentId, latestOnly, cancellationToken);
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                throw new DownstreamBadRequestException(
                    ServiceName,
                    ExtractErrorMessage(response.Error?.Content) ?? "Некорректный идентификатор задания.");
            }

            EnsureSuccessOrThrow(response);
            return response.Content!;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw Unavailable(ex);
        }
    }

    public async Task<ServiceHealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await api.CheckHealthAsync(cancellationToken);
            return response.IsSuccessStatusCode
                ? new ServiceHealthStatusDto(ServiceName, true, "Healthy")
                : new ServiceHealthStatusDto(ServiceName, false, "Unhealthy", $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return new ServiceHealthStatusDto(ServiceName, false, "Unreachable", ex.Message);
        }
    }

    private static void EnsureSuccessOrThrow<T>(ApiResponse<T> response)
    {
        if (!response.IsSuccessStatusCode || response.Content is null)
        {
            throw new DownstreamServiceUnavailableException(
                ServiceName,
                $"Сервис анализа сборки (File Analysis Service) вернул ошибку HTTP {(int)response.StatusCode}.");
        }
    }

    private static DownstreamServiceUnavailableException Unavailable(Exception ex) =>
        new(
            ServiceName,
            "Сервис анализа сборки (File Analysis Service) временно недоступен. Отчёты и аналитика сейчас не могут быть получены.",
            innerException: ex);

    private static string? ExtractErrorMessage(string? json) => ExtractJsonProperty(json, "message");
    private static string? ExtractTargetService(string? json) => ExtractJsonProperty(json, "targetService");

    private static string? ExtractJsonProperty(string? json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }
        catch
        {
            return null;
        }
    }
}
