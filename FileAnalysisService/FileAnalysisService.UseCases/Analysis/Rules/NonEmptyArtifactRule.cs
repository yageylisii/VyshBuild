using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis.Rules;

internal sealed class NonEmptyArtifactRule : IBuildCheckRule
{
    public BuildCheckItem Evaluate(ArtifactInspectionContext context)
    {
        if (context.TotalSizeBytes <= 0)
        {
            return new BuildCheckItem(
                ruleCode: "NON_EMPTY_ARTIFACT",
                ruleName: "Проверка непустого артефакта",
                passed: false,
                severity: CheckSeverity.Error,
                message: "Отправленный файл пуст (0 байт).");
        }

        if (context.IsCorruptedArchive)
        {
            return new BuildCheckItem(
                ruleCode: "NON_EMPTY_ARTIFACT",
                ruleName: "Проверка непустого артефакта",
                passed: false,
                severity: CheckSeverity.Error,
                message: "ZIP-архив повреждён или имеет некорректный формат.");
        }

        if (context.Files.Count == 0 || context.Files.All(f => f.SizeBytes <= 0))
        {
            return new BuildCheckItem(
                ruleCode: "NON_EMPTY_ARTIFACT",
                ruleName: "Проверка непустого артефакта",
                passed: false,
                severity: CheckSeverity.Error,
                message: "Архив не содержит непустых файлов.");
        }

        return new BuildCheckItem(
            ruleCode: "NON_EMPTY_ARTIFACT",
            ruleName: "Проверка непустого артефакта",
            passed: true,
            severity: CheckSeverity.Info,
            message: $"Артефакт корректен (размер: {context.TotalSizeBytes} байт, файлов: {context.Files.Count}).");
    }
}
