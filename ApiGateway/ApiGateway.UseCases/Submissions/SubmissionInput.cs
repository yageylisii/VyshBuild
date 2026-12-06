namespace ApiGateway.UseCases.Submissions;

internal static class SubmissionInput
{
    public static (string StudentName, string AssignmentId) Validate(string studentName, string assignmentId)
    {
        return (Required(studentName, "studentName", 256), Required(assignmentId, "assignmentId", 128));
    }

    private static string Required(string value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"Поле '{field}' обязательно для заполнения.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"Поле '{field}' должно содержать не более {maxLength} символов.");

        return trimmed;
    }
}
