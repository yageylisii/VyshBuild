using FileStoringService.UseCases.Storage;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.UseCases.Files.DownloadFile;

public sealed record DownloadFileRequest(Guid ArtifactId);

public sealed record DownloadFileResponse(
    Stream Content,
    string FileName,
    string ContentType
);

public interface IDownloadFileRequestHandler
{
    Task<DownloadFileResponse?> HandleAsync(DownloadFileRequest request, CancellationToken cancellationToken = default);
}

internal sealed class DownloadFileRequestHandler(
    IDataContext db,
    IFileBinaryStorage binaryStorage) : IDownloadFileRequestHandler
{
    public async Task<DownloadFileResponse?> HandleAsync(DownloadFileRequest request, CancellationToken cancellationToken = default)
    {
        var file = await db.StoredFiles.SingleOrDefaultAsync(f => f.Id == request.ArtifactId, cancellationToken);
        if (file is null)
            return null;

        var stream = await binaryStorage.OpenReadAsync(file.StorageKey, cancellationToken);
        if (stream is null)
            throw new FileNotFoundException($"Содержимое файла '{request.ArtifactId}' не найдено в хранилище.");

        return new DownloadFileResponse(stream, file.OriginalFileName, file.ContentType);
    }
}
