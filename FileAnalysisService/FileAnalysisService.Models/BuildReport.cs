namespace FileAnalysisService.Models;

// отчёт о проверке сдачи
// итог определяется результатами отдельных правил
public sealed class BuildReport
{
    private readonly List<BuildCheckItem> _checks = [];

    private BuildReport()
    {
    }

    public BuildReport(
        Guid id,
        Guid submissionId,
        string detectedProjectType,
        IEnumerable<BuildCheckItem> checks,
        DateTimeOffset analyzedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Идентификатор отчёта не может быть пустым.", nameof(id));

        if (submissionId == Guid.Empty)
            throw new ArgumentException("Идентификатор сдачи не может быть пустым.", nameof(submissionId));

        ArgumentNullException.ThrowIfNull(checks);
        var checkList = checks.ToList();
        if (checkList.Count == 0)
            throw new ArgumentException("Отчёт должен содержать хотя бы один результат проверки.", nameof(checks));

        Id = id;
        SubmissionId = submissionId;
        DetectedProjectType = string.IsNullOrWhiteSpace(detectedProjectType) ? "Unknown" : detectedProjectType.Trim();
        _checks = checkList;
        AnalyzedAt = analyzedAt;

        var failedErrors = _checks.Where(c => !c.Passed && c.Severity == CheckSeverity.Error).ToList();
        IsSuccess = failedErrors.Count == 0;
        Status = IsSuccess ? BuildStatus.Passed : BuildStatus.Failed;
        Summary = BuildSummary(IsSuccess, DetectedProjectType, failedErrors, _checks);
    }

    public Guid Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public BuildStatus Status { get; private set; }
    public bool IsSuccess { get; private set; }
    public string DetectedProjectType { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public DateTimeOffset AnalyzedAt { get; private set; }
    public IReadOnlyList<BuildCheckItem> Checks => _checks;

    private static string BuildSummary(
        bool isSuccess,
        string projectType,
        IReadOnlyList<BuildCheckItem> failedErrors,
        IReadOnlyList<BuildCheckItem> allChecks)
    {
        if (!isSuccess)
        {
            var reasons = string.Join("; ", failedErrors.Select(e => e.Message));
            return $"Сборка не пройдена ({projectType}): {reasons}";
        }

        var warningsCount = allChecks.Count(c => !c.Passed && c.Severity == CheckSeverity.Warning);
        return warningsCount > 0
            ? $"Проверка на собираемость успешно пройдена ({projectType}), предупреждений: {warningsCount}."
            : $"Проверка на собираемость успешно пройдена ({projectType}). Если зелёное — можно спать!";
    }
}
