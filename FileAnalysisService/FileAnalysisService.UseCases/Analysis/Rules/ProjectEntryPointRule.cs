using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis.Rules;

internal sealed class ProjectEntryPointRule : IBuildCheckRule
{
    public BuildCheckItem Evaluate(ArtifactInspectionContext context)
    {
        var files = context.Files;

        var (hasMarker, markerDescription) = context.DetectedProjectType switch
        {
            ".NET / C#" => CheckDotNet(files, context.IsZipArchive),
            "Python" => CheckPython(files, context.IsZipArchive),
            "Java / Kotlin" => CheckJvm(files, context.IsZipArchive),
            "JavaScript / TypeScript" => CheckNode(files, context.IsZipArchive),
            "C / C++" => CheckCpp(files, context.IsZipArchive),
            "Go" => CheckGo(files, context.IsZipArchive),
            "Rust" => CheckRust(files, context.IsZipArchive),
            _ => (false, "Конфигурация сборки или входная точка проекта не распознана.")
        };

        if (!hasMarker)
        {
            return new BuildCheckItem(
                ruleCode: "PROJECT_STRUCTURE",
                ruleName: "Структура проекта и точка входа",
                passed: false,
                severity: CheckSeverity.Error,
                message: markerDescription);
        }

        return new BuildCheckItem(
            ruleCode: "PROJECT_STRUCTURE",
            ruleName: "Структура проекта и точка входа",
            passed: true,
            severity: CheckSeverity.Info,
            message: markerDescription);
    }

    private static (bool, string) CheckDotNet(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        var hasCsproj = files.Any(f => f.Extension == ".csproj" && f.SizeBytes > 0);
        var hasCs = files.Any(f => f.Extension == ".cs" && f.SizeBytes > 0);
        if (hasCsproj && hasCs)
            return (true, "Обнаружена корректная структура .NET проекта (.csproj и исходники .cs).");

        if (!isZip && hasCs)
            return (true, "Обнаружен одиночный исходный файл C#.");

        return (false, "Для архива .NET проекта требуется файл проекта (.csproj) и непустые файлы .cs.");
    }

    private static (bool, string) CheckPython(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        if (!isZip && files.Any(f => f.Extension == ".py" && f.SizeBytes > 0))
            return (true, "Обнаружен одиночный Python-скрипт.");

        var hasEntryOrManifest = files.Any(f =>
            f.FileName is "main.py" or "app.py" or "__main__.py" or "manage.py" or "pyproject.toml" or "requirements.txt" or "setup.py");
        var hasPy = files.Any(f => f.Extension == ".py" && f.SizeBytes > 0);

        return hasEntryOrManifest && hasPy
            ? (true, "Обнаружена точка входа или конфигурация Python-проекта (main.py / pyproject.toml / requirements.txt).")
            : (false, "В архиве Python-проекта отсутствует входная точка (main.py / app.py) или описание проекта (pyproject.toml / requirements.txt).");
    }

    private static (bool, string) CheckJvm(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        if (!isZip && files.Any(f => f.Extension is ".java" or ".kt" && f.SizeBytes > 0))
            return (true, "Обнаружен одиночный исходный файл Java/Kotlin.");

        var hasBuildFile = files.Any(f => f.FileName is "pom.xml" or "build.gradle" or "build.gradle.kts");
        return hasBuildFile
            ? (true, "Обнаружен сборочный манифест JVM-проекта (Maven / Gradle).")
            : (false, "В архиве Java/Kotlin проекта отсутствует сборочный файл (pom.xml / build.gradle).");
    }

    private static (bool, string) CheckNode(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        if (!isZip && files.Any(f => f.Extension is ".js" or ".ts" && f.SizeBytes > 0))
            return (true, "Обнаружен одиночный файл JS/TS.");

        var hasPackageJson = files.Any(f => f.FileName == "package.json" && f.SizeBytes > 0);
        return hasPackageJson
            ? (true, "Обнаружен манифест package.json и исходный код JS/TS.")
            : (false, "В архиве JS/TS проекта отсутствует package.json.");
    }

    private static (bool, string) CheckCpp(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        if (!isZip && files.Any(f => f.Extension is ".c" or ".cpp" or ".cc" && f.SizeBytes > 0))
            return (true, "Обнаружен одиночный исходный файл C/C++.");

        var hasBuildOrMain = files.Any(f =>
            f.FileName is "CMakeLists.txt" or "Makefile" or "main.c" or "main.cpp");

        return hasBuildOrMain
            ? (true, "Обнаружена конфигурация сборки (CMakeLists.txt / Makefile) или точка входа main.")
            : (false, "В архиве C/C++ проекта отсутствует CMakeLists.txt, Makefile или точка входа main.c/main.cpp.");
    }

    private static (bool, string) CheckGo(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        var hasGo = !isZip || files.Any(f => f.FileName is "go.mod" or "main.go");
        return hasGo
            ? (true, "Обнаружен Go-модуль (go.mod / main.go).")
            : (false, "В архиве Go-проекта отсутствует go.mod или main.go.");
    }

    private static (bool, string) CheckRust(IReadOnlyList<InspectedFileEntry> files, bool isZip)
    {
        var hasCargo = !isZip || files.Any(f => f.FileName == "Cargo.toml");
        return hasCargo
            ? (true, "Обнаружен манифест Rust-проекта (Cargo.toml).")
            : (false, "В архиве Rust-проекта отсутствует Cargo.toml.");
    }
}
