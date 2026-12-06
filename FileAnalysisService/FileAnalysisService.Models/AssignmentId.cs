namespace FileAnalysisService.Models;

// идентификатор задания
public sealed record AssignmentId
{
    public string Value { get; }

    public AssignmentId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Идентификатор задания не может быть пустым.", nameof(value));

        var normalized = value.Trim();
        if (normalized.Length > 128)
            throw new ArgumentException("Идентификатор задания не может быть длиннее 128 символов.", nameof(value));

        Value = normalized;
    }

    public override string ToString() => Value;
}
