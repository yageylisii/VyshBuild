using FileAnalysisService.Models;

namespace FileAnalysisService.UseCases.Analysis;

public sealed record InspectedFileEntry(
    string RelativePath,
    string FileName,
    string Extension,
    long SizeBytes
);

public sealed record ArtifactInspectionContext(
    string OriginalFileName,
    long TotalSizeBytes,
    bool IsZipArchive,
    bool IsCorruptedArchive,
    string DetectedProjectType,
    IReadOnlyList<InspectedFileEntry> Files
);

public interface IArtifactInspector
{
    ArtifactInspectionContext Inspect(string fileName, long sizeBytes, byte[] content);
}

public interface IBuildCheckRule
{
    BuildCheckItem Evaluate(ArtifactInspectionContext context);
}

public sealed record BuildAnalysisOutcome(
    string DetectedProjectType,
    IReadOnlyList<BuildCheckItem> Checks
);

public interface IBuildAnalyzer
{
    BuildAnalysisOutcome Analyze(string fileName, long sizeBytes, byte[] content);
}
