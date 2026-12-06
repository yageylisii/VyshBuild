namespace FileStoringService.Models;

// сохранённый файл домашней работы
public sealed class StoredFile
{
    public const int MaxFileNameLength = 512;
    public const int MaxContentTypeLength = 256;

    private StoredFile()
    {
    }

    public StoredFile(
        Guid id,
        string originalFileName,
        string contentType,
        long sizeBytes,
        FileHash hash,
        string storageKey,
        DateTimeOffset uploadedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Идентификатор файла не может быть пустым.", nameof(id));

        if (sizeBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "Размер файла не может быть отрицательным.");

        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException("Ключ хранения не может быть пустым.", nameof(storageKey));

        Id = id;
        OriginalFileName = NormalizeFileName(originalFileName);
        ContentType = NormalizeContentType(contentType);
        SizeBytes = sizeBytes;
        Hash = hash ?? throw new ArgumentNullException(nameof(hash));
        StorageKey = storageKey.Trim();
        UploadedAt = uploadedAt;
    }

    public Guid Id { get; private set; }
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public FileHash Hash { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public DateTimeOffset UploadedAt { get; private set; }

    public static string NormalizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Имя файла обязательно для заполнения.", nameof(fileName));

        var normalized = fileName.Trim();
        if (normalized.Length > MaxFileNameLength)
            throw new ArgumentException($"Имя файла не может быть длиннее {MaxFileNameLength} символов.", nameof(fileName));

        return normalized;
    }

    public static string NormalizeContentType(string contentType)
    {
        var normalized = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();
        if (normalized.Length > MaxContentTypeLength)
            throw new ArgumentException($"Тип содержимого не может быть длиннее {MaxContentTypeLength} символов.", nameof(contentType));

        return normalized;
    }
}
