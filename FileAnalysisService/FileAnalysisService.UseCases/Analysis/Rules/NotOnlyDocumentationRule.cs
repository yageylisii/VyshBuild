using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis.Rules;

internal sealed class NotOnlyDocumentationRule : IBuildCheckRule
{
    public BuildCheckItem Evaluate(ArtifactInspectionContext context)
    {
        if (context.Files.Count == 0)
        {
            return new BuildCheckItem(
                ruleCode: "NOT_ONLY_README",
                ruleName: "Наличие файлов помимо документации",
                passed: false,
                severity: CheckSeverity.Error,
                message: "Файлы проекта отсутствуют.");
        }

        var nonDocFiles = context.Files.Where(f => !ArtifactInspector.IsDocumentationOnly(f)).ToList();
        if (nonDocFiles.Count == 0)
        {
            return new BuildCheckItem(
                ruleCode: "NOT_ONLY_README",
                ruleName: "Наличие файлов помимо документации",
                passed: false,
                severity: CheckSeverity.Error,
                message: "В сдаче обнаружена только документация (например, один README) без файлов кода или сборки.");
        }

        return new BuildCheckItem(
            ruleCode: "NOT_ONLY_README",
            ruleName: "Наличие файлов помимо документации",
            passed: true,
            severity: CheckSeverity.Info,
            message: $"Обнаружено {nonDocFiles.Count} технических файлов помимо документации.");
    }
}
