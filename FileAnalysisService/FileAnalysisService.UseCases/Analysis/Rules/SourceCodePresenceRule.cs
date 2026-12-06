using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis.Rules;

internal sealed class SourceCodePresenceRule : IBuildCheckRule
{
    private static readonly HashSet<string> SourceExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".py", ".java", ".kt", ".js", ".ts", ".tsx", ".jsx",
        ".cpp", ".cc", ".c", ".h", ".hpp", ".go", ".rs", ".swift", ".rb", ".php"
    };

    public BuildCheckItem Evaluate(ArtifactInspectionContext context)
    {
        var nonEmptySourceFiles = context.Files
            .Where(f => SourceExtensions.Contains(f.Extension) && f.SizeBytes > 0)
            .ToList();

        if (nonEmptySourceFiles.Count == 0)
        {
            return new BuildCheckItem(
                ruleCode: "SOURCE_CODE_PRESENT",
                ruleName: "Наличие исходного кода",
                passed: false,
                severity: CheckSeverity.Error,
                message: "Не найдено ни одного непустого файла с исходным кодом поддерживаемых языков.");
        }

        return new BuildCheckItem(
            ruleCode: "SOURCE_CODE_PRESENT",
            ruleName: "Наличие исходного кода",
            passed: true,
            severity: CheckSeverity.Info,
            message: $"Найдено непустых файлов исходного кода: {nonEmptySourceFiles.Count}.");
    }
}
