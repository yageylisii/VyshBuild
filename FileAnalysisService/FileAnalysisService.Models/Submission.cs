namespace FileAnalysisService.Models;

// сдача домашней работы студентом
public sealed class Submission
{
    public const int MaxStudentNameLength = 256;

    private Submission()
    {
    }

    public Submission(
        Guid id,
        string studentName,
        AssignmentId assignmentId,
        Guid artifactId,
        string fileName,
        long fileSizeBytes,
        int attemptNumber,
        DateTimeOffset submittedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Идентификатор сдачи не может быть пустым.", nameof(id));

        if (artifactId == Guid.Empty)
            throw new ArgumentException("Идентификатор файла не может быть пустым.", nameof(artifactId));

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Имя файла не может быть пустым.", nameof(fileName));

        if (fileSizeBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(fileSizeBytes), "Размер файла не может быть отрицательным.");

        if (attemptNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(attemptNumber), "Номер попытки должен быть не меньше 1.");

        Id = id;
        StudentName = NormalizeStudentName(studentName);
        AssignmentId = assignmentId ?? throw new ArgumentNullException(nameof(assignmentId));
        ArtifactId = artifactId;
        FileName = fileName.Trim();
        FileSizeBytes = fileSizeBytes;
        AttemptNumber = attemptNumber;
        SubmittedAt = submittedAt;
    }

    public Guid Id { get; private set; }
    public string StudentName { get; private set; } = null!;
    public AssignmentId AssignmentId { get; private set; } = null!;
    public Guid ArtifactId { get; private set; }
    public string FileName { get; private set; } = null!;
    public long FileSizeBytes { get; private set; }
    public int AttemptNumber { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }

    public static string NormalizeStudentName(string studentName)
    {
        if (string.IsNullOrWhiteSpace(studentName))
            throw new ArgumentException("Имя студента обязательно для заполнения.", nameof(studentName));

        var normalized = studentName.Trim();
        if (normalized.Length > MaxStudentNameLength)
            throw new ArgumentException($"Имя студента не может быть длиннее {MaxStudentNameLength} символов.", nameof(studentName));

        return normalized;
    }
}
