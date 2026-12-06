using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Exceptions;
using Refit;

namespace ApiGateway.Infrastructure.ExternalServices.FileStoring;

internal sealed class FileStoringGatewayOptions
{
    public required string BaseUrl { get; set; }
}

internal interface IFileStoringRefitApi
{
    [Get("/files/{id}")]
    Task<ApiResponse<StoredArtifactDto>> GetMetadataAsync(Guid id, CancellationToken cancellationToken = default);

    [Get("/health")]
    Task<HttpResponseMessage> CheckHealthAsync(CancellationToken cancellationToken = default);
}

internal sealed class FileStoringGatewayClient(
    HttpClient httpClient,
    IFileStoringRefitApi refitApi) : IFileStoringGatewayClient
{
    private const string ServiceName = "FileStoringService";

    public async Task<StoredArtifactDto> UploadFileAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var multipart = new MultipartFormDataContent();
            using var streamContent = new StreamContent(content);
            var safeContentType = string.IsNullOrWhiteSpace(contentType)
                ? "application/octet-stream"
                : contentType;

            if (MediaTypeHeaderValue.TryParse(safeContentType, out var mediaType))
                streamContent.Headers.ContentType = mediaType;

            multipart.Add(streamContent, "file", fileName);

            using var response = await httpClient.PostAsync("/files", multipart, cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new DownstreamBadRequestException(ServiceName, $"Некорректный запрос при загрузке файла: {body}");
            }

            if ((int)response.StatusCode >= 500 || !response.IsSuccessStatusCode)
            {
                throw new DownstreamServiceUnavailableException(
                    ServiceName,
                    $"Сервис хранения файлов (File Storing Service) вернул ошибку HTTP {(int)response.StatusCode}.");
            }

            var dto = await response.Content.ReadFromJsonAsync<StoredArtifactDto>(cancellationToken: cancellationToken);
            return dto ?? throw new DownstreamServiceUnavailableException(ServiceName, "Пустой ответ от сервиса хранения файлов.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DownstreamServiceUnavailableException(
                ServiceName,
                "Сервис хранения файлов (File Storing Service) временно недоступен. Попробуйте отправить работу позже.",
                innerException: ex);
        }
    }

    public async Task<StoredArtifactDto?> GetFileMetadataAsync(Guid artifactId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await refitApi.GetMetadataAsync(artifactId, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            if ((int)response.StatusCode >= 500 || !response.IsSuccessStatusCode)
            {
                throw new DownstreamServiceUnavailableException(
                    ServiceName,
                    $"Сервис хранения файлов вернул ошибку HTTP {(int)response.StatusCode}.");
            }

            return response.Content;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new DownstreamServiceUnavailableException(
                ServiceName,
                "Сервис хранения файлов (File Storing Service) временно недоступен.",
                innerException: ex);
        }
    }

    public async Task<ArtifactDownloadDto?> DownloadFileAsync(Guid artifactId, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await httpClient.GetAsync(
                $"/files/{artifactId}/download",
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                response.Dispose();
                return null;
            }

            if ((int)response.StatusCode >= 500 || !response.IsSuccessStatusCode)
            {
                var code = (int)response.StatusCode;
                response.Dispose();
                throw new DownstreamServiceUnavailableException(
                    ServiceName,
                    $"Сервис хранения файлов вернул ошибку HTTP {code} при скачивании артефакта.");
            }

            var metadata = await GetFileMetadataAsync(artifactId, cancellationToken);
            var fileName = metadata?.FileName
                           ?? response.Content.Headers.ContentDisposition?.FileNameStar
                           ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                           ?? $"{artifactId}.bin";

            var contentType = metadata?.ContentType
                              ?? response.Content.Headers.ContentType?.ToString()
                              ?? "application/octet-stream";

            var memoryStream = new MemoryStream();
            await response.Content.CopyToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;
            response.Dispose();

            return new ArtifactDownloadDto(memoryStream, fileName, contentType);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            response?.Dispose();
            throw new DownstreamServiceUnavailableException(
                ServiceName,
                "Сервис хранения файлов (File Storing Service) временно недоступен. Невозможно скачать файл.",
                innerException: ex);
        }
    }

    public async Task<ServiceHealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await refitApi.CheckHealthAsync(cancellationToken);
            return response.IsSuccessStatusCode
                ? new ServiceHealthStatusDto(ServiceName, true, "Healthy")
                : new ServiceHealthStatusDto(ServiceName, false, "Unhealthy", $"HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return new ServiceHealthStatusDto(ServiceName, false, "Unreachable", ex.Message);
        }
    }
}
