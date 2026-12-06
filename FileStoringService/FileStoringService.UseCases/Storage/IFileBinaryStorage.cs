namespace FileStoringService.UseCases.Storage;

public sealed record StoredBinaryResult(
    string StorageKey,
    long SizeBytes,
    string Sha256Hash
);

public interface IFileBinaryStorage
{
    Task<StoredBinaryResult> SaveAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default);

    void DeleteBestEffort(string storageKey);
}
