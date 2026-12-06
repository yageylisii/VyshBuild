using Refit;

namespace FileAnalysisService.Infrastructure.ExternalServices.FileStoring;

internal sealed class FileStoringApiOptions
{
    public required string BaseUrl { get; set; }
}

internal sealed record FileMetadataApiResponse(
    Guid ArtifactId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset UploadedAt
);

internal interface IFileStoringServiceApi
{
    [Get("/files/{id}")]
    Task<ApiResponse<FileMetadataApiResponse>> GetFileMetadataAsync(Guid id, CancellationToken cancellationToken = default);

    [Get("/files/{id}/download")]
    Task<ApiResponse<HttpContent>> DownloadFileAsync(Guid id, CancellationToken cancellationToken = default);
}
