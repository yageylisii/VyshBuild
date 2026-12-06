using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis.Rules;

internal sealed class CleanWorkspaceRule : IBuildCheckRule
{
    private static readonly string[] IgnoredDirectories =
    [
        "bin/", "obj/", "node_modules/", "__pycache__/", ".venv/", "venv/", "target/"
    ];

    public BuildCheckItem Evaluate(ArtifactInspectionContext context)
    {
        if (!context.IsZipArchive || context.Files.Count == 0)
        {
            return new BuildCheckItem(
                ruleCode: "CLEAN_ARCHIVE",
                ruleName: "Чистота сдаваемого архива",
                passed: true,
                severity: CheckSeverity.Info,
                message: "Лишние каталоги сборки не обнаружены.");
        }

        var polluted = context.Files.Any(f =>
            IgnoredDirectories.Any(dir =>
                f.RelativePath.StartsWith(dir, StringComparison.OrdinalIgnoreCase) ||
                f.RelativePath.Contains($"/{dir}", StringComparison.OrdinalIgnoreCase)));

        if (polluted)
        {
            return new BuildCheckItem(
                ruleCode: "CLEAN_ARCHIVE",
                ruleName: "Чистота сдаваемого архива",
                passed: false,
                severity: CheckSeverity.Warning,
                message: "В архиве присутствуют сборочные артефакты или зависимости (bin/obj/node_modules/__pycache__). Рекомендуется исключать их при сдаче.");
        }

        return new BuildCheckItem(
            ruleCode: "CLEAN_ARCHIVE",
            ruleName: "Чистота сдаваемого архива",
            passed: true,
            severity: CheckSeverity.Info,
            message: "Архив не содержит временных папок сборки и кэша зависимостей.");
    }
}
