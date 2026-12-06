using System.Security.Cryptography;
using FileStoringService.UseCases.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FileStoringService.Infrastructure.Storage;

internal sealed class LocalFileBinaryStorage(
    IOptions<FileStorageOptions> options,
    ILogger<LocalFileBinaryStorage> logger) : IFileBinaryStorage
{
    private readonly string _rootPath = Path.GetFullPath(options.Value.RootPath);

    public async Task<StoredBinaryResult> SaveAsync(
        Stream content,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_rootPath);

        var safeExtension = Path.GetExtension(Path.GetFileName(originalFileName));
        if (safeExtension.Length > 32)
            safeExtension = string.Empty;

        var storageKey = $"{Guid.NewGuid():N}{safeExtension}";
        var fullPath = GetSafeFullPath(storageKey);
        var temporaryPath = fullPath + ".uploading";

        using var sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long totalBytes = 0;

        try
        {
            await using (var fileStream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                int bytesRead;
                while ((bytesRead = await content.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                    sha256.AppendData(buffer, 0, bytesRead);
                    totalBytes += bytesRead;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, fullPath);
        }
        catch
        {
            TryDeleteFile(temporaryPath);
            throw;
        }

        var hashHex = Convert.ToHexStringLower(sha256.GetHashAndReset());
        return new StoredBinaryResult(storageKey, totalBytes, hashHex);
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = GetSafeFullPath(storageKey);
        if (!File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public void DeleteBestEffort(string storageKey) => TryDeleteFile(GetSafeFullPath(storageKey));

    private void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not remove incomplete artifact {ArtifactFile}", Path.GetFileName(path));
        }
    }

    private string GetSafeFullPath(string storageKey)
    {
        var fileNameOnly = Path.GetFileName(storageKey);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, fileNameOnly));
        if (!combined.StartsWith(_rootPath, StringComparison.Ordinal))
            throw new InvalidOperationException("Некорректный путь к файлу в хранилище.");

        return combined;
    }
}
