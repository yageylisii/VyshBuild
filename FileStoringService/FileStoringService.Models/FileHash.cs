namespace FileStoringService.Models;

// хеш SHA-256 сохранённого файла
public sealed record FileHash
{
    public string Value { get; }

    public FileHash(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Хеш файла не может быть пустым.", nameof(value));

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length != 64 || !normalized.All(Uri.IsHexDigit))
            throw new ArgumentException("Хеш SHA-256 должен содержать 64 шестнадцатеричных символа.", nameof(value));

        Value = normalized;
    }

    public override string ToString() => Value;
}
