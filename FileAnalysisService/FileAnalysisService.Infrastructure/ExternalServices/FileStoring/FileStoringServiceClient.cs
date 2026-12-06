using System.Net;
using FileAnalysisService.UseCases.Exceptions;
using FileAnalysisService.UseCases.ExternalServices;

namespace FileAnalysisService.Infrastructure.ExternalServices.FileStoring;

internal sealed class FileStoringServiceClient(IFileStoringServiceApi api) : IArtifactStorageClient
{
    public async Task<FetchedArtifact?> GetArtifactAsync(Guid artifactId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var metadataResult = await api.GetFileMetadataAsync(artifactId, cancellationToken);
            if (metadataResult.StatusCode == HttpStatusCode.NotFound)
                return null;

            if ((int)metadataResult.StatusCode >= 500)
            {
                throw new ExternalServiceUnavailableException(
                    "FileStoringService",
                    $"Сервис хранения файлов вернул ошибку {(int)metadataResult.StatusCode}.");
            }

            if (!metadataResult.IsSuccessStatusCode || metadataResult.Content is null)
            {
                throw new InvalidOperationException(
                    $"Unexpected response from FileStoringService when reading metadata: {(int)metadataResult.StatusCode}");
            }

            using var downloadResult = await api.DownloadFileAsync(artifactId, cancellationToken);
            if (downloadResult.StatusCode == HttpStatusCode.NotFound)
                return null;

            if ((int)downloadResult.StatusCode >= 500 || !downloadResult.IsSuccessStatusCode || downloadResult.Content is null)
            {
                throw new ExternalServiceUnavailableException(
                    "FileStoringService",
                    $"Не удалось загрузить содержимое артефакта из сервиса хранения файлов (HTTP {(int)downloadResult.StatusCode}).");
            }

            var bytes = await downloadResult.Content.ReadAsByteArrayAsync(cancellationToken);
            var metadata = metadataResult.Content;

            return new FetchedArtifact(
                ArtifactId: metadata.ArtifactId,
                FileName: metadata.FileName,
                ContentType: metadata.ContentType,
                SizeBytes: metadata.SizeBytes,
                Content: bytes);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ExternalServiceUnavailableException(
                "FileStoringService",
                "Сервис хранения файлов (File Storing Service) недоступен при попытке получить артефакт для анализа.",
                ex);
        }
    }
}
