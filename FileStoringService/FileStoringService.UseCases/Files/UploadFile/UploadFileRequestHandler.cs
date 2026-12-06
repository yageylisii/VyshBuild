using FileStoringService.Models;
using FileStoringService.UseCases.Storage;

namespace FileStoringService.UseCases.Files.UploadFile;

internal sealed class UploadFileRequestHandler(
    IDataContext db,
    IFileBinaryStorage binaryStorage,
    TimeProvider timeProvider) : IUploadFileRequestHandler
{
    public async Task<UploadFileResponse> HandleAsync(UploadFileRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request.Content);

        var fileName = StoredFile.NormalizeFileName(request.FileName);
        var contentType = StoredFile.NormalizeContentType(request.ContentType);
        var savedBinary = await binaryStorage.SaveAsync(request.Content, fileName, cancellationToken);

        var storedFile = new StoredFile(
            id: Guid.NewGuid(),
            originalFileName: fileName,
            contentType: contentType,
            sizeBytes: savedBinary.SizeBytes,
            hash: new FileHash(savedBinary.Sha256Hash),
            storageKey: savedBinary.StorageKey,
            uploadedAt: timeProvider.GetUtcNow());

        try
        {
            await db.SaveFileAsync(storedFile, cancellationToken);
        }
        catch (FileMetadataNotSavedException)
        {
            binaryStorage.DeleteBestEffort(savedBinary.StorageKey);
            throw;
        }

        return new UploadFileResponse(
            storedFile.Id,
            storedFile.OriginalFileName,
            storedFile.ContentType,
            storedFile.SizeBytes,
            storedFile.Hash.Value,
            storedFile.UploadedAt);
    }
}
