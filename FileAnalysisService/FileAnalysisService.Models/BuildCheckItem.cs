namespace FileAnalysisService.Models;

// результат одного правила проверки
public sealed record BuildCheckItem
{
    private BuildCheckItem()
    {
    }

    public BuildCheckItem(
        string ruleCode,
        string ruleName,
        bool passed,
        CheckSeverity severity,
        string message)
    {
        if (string.IsNullOrWhiteSpace(ruleCode))
            throw new ArgumentException("Код правила не может быть пустым.", nameof(ruleCode));

        if (string.IsNullOrWhiteSpace(ruleName))
            throw new ArgumentException("Название правила не может быть пустым.", nameof(ruleName));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Сообщение проверки не может быть пустым.", nameof(message));

        RuleCode = ruleCode.Trim();
        RuleName = ruleName.Trim();
        Passed = passed;
        Severity = severity;
        Message = message.Trim();
    }

    public string RuleCode { get; private set; } = null!;
    public string RuleName { get; private set; } = null!;
    public bool Passed { get; private set; }
    public CheckSeverity Severity { get; private set; }
    public string Message { get; private set; } = null!;
}
