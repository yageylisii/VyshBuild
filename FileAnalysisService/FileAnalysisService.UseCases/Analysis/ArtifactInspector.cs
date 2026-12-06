using System.IO.Compression;

namespace FileAnalysisService.UseCases.Analysis;

internal sealed class ArtifactInspector : IArtifactInspector
{
    public ArtifactInspectionContext Inspect(string fileName, long sizeBytes, byte[] content)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var isZip = extension == ".zip";

        if (!isZip)
        {
            var singleEntry = sizeBytes > 0
                ? new List<InspectedFileEntry>
                {
                    new(fileName, Path.GetFileName(fileName), extension, sizeBytes)
                }
                : [];

            var singleType = DetectProjectType(singleEntry);
            return new ArtifactInspectionContext(
                OriginalFileName: fileName,
                TotalSizeBytes: sizeBytes,
                IsZipArchive: false,
                IsCorruptedArchive: false,
                DetectedProjectType: singleType,
                Files: singleEntry);
        }

        if (sizeBytes == 0 || content.Length == 0)
        {
            return new ArtifactInspectionContext(
                OriginalFileName: fileName,
                TotalSizeBytes: 0,
                IsZipArchive: true,
                IsCorruptedArchive: false,
                DetectedProjectType: "Empty Archive",
                Files: []);
        }

        try
        {
            using var memoryStream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(memoryStream, ZipArchiveMode.Read, leaveOpen: false);

            var entries = new List<InspectedFileEntry>();
            foreach (var entry in archive.Entries)
            {
                var normalizedPath = entry.FullName.Replace('\\', '/').Trim('/');
                if (string.IsNullOrWhiteSpace(normalizedPath) || entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                    continue;

                if (IsSystemNoiseFile(normalizedPath))
                    continue;

                var entryName = Path.GetFileName(normalizedPath);
                var entryExt = Path.GetExtension(entryName).ToLowerInvariant();
                entries.Add(new InspectedFileEntry(normalizedPath, entryName, entryExt, entry.Length));
            }

            var projectType = DetectProjectType(entries);
            return new ArtifactInspectionContext(
                OriginalFileName: fileName,
                TotalSizeBytes: sizeBytes,
                IsZipArchive: true,
                IsCorruptedArchive: false,
                DetectedProjectType: projectType,
                Files: entries);
        }
        catch (InvalidDataException)
        {
            return new ArtifactInspectionContext(
                OriginalFileName: fileName,
                TotalSizeBytes: sizeBytes,
                IsZipArchive: true,
                IsCorruptedArchive: true,
                DetectedProjectType: "Corrupted Archive",
                Files: []);
        }
    }

    private static bool IsSystemNoiseFile(string path)
    {
        return path.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith("/.DS_Store", StringComparison.OrdinalIgnoreCase)
               || path.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith("/Thumbs.db", StringComparison.OrdinalIgnoreCase);
    }

    private static string DetectProjectType(IReadOnlyList<InspectedFileEntry> files)
    {
        if (files.Count == 0)
            return "Unknown";

        if (files.Any(f => f.Extension is ".csproj" or ".sln" or ".slnx" or ".cs"))
            return ".NET / C#";

        if (files.Any(f => f.Extension == ".py" || f.FileName is "pyproject.toml" or "requirements.txt"))
            return "Python";

        if (files.Any(f => f.Extension is ".java" or ".kt" || f.FileName is "pom.xml" or "build.gradle" or "build.gradle.kts"))
            return "Java / Kotlin";

        if (files.Any(f => f.Extension is ".ts" or ".tsx" or ".js" or ".jsx" || f.FileName == "package.json"))
            return "JavaScript / TypeScript";

        if (files.Any(f => f.Extension is ".cpp" or ".cc" or ".c" or ".hpp" or ".h" || f.FileName is "CMakeLists.txt" or "Makefile"))
            return "C / C++";

        if (files.Any(f => f.Extension == ".go" || f.FileName == "go.mod"))
            return "Go";

        if (files.Any(f => f.Extension == ".rs" || f.FileName == "Cargo.toml"))
            return "Rust";

        if (files.All(IsDocumentationOnly))
            return "Documentation Only";

        return "Generic Source";
    }

    internal static bool IsDocumentationOnly(InspectedFileEntry file)
    {
        if (file.Extension is ".md" or ".txt" or ".pdf" or ".doc" or ".docx" or ".rtf")
            return true;

        return file.FileName.Equals("LICENSE", StringComparison.OrdinalIgnoreCase)
               || file.FileName.Equals(".gitignore", StringComparison.OrdinalIgnoreCase)
               || file.FileName.Equals("README", StringComparison.OrdinalIgnoreCase);
    }
}
