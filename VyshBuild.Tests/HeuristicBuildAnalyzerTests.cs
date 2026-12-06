using System.IO.Compression;
using System.Text;
using FileAnalysisService.Models;
using FileAnalysisService.UseCases.Analysis;
using FileAnalysisService.UseCases.Analysis.Rules;

namespace VyshBuild.Tests;

public sealed class HeuristicBuildAnalyzerTests
{
    private static HeuristicBuildAnalyzer CreateAnalyzer() =>
        new(
            new ArtifactInspector(),
            [
                new NonEmptyArtifactRule(),
                new NotOnlyDocumentationRule(),
                new SourceCodePresenceRule(),
                new ProjectEntryPointRule(),
                new CleanWorkspaceRule()
            ]);

    [Fact]
    public void Analyze_ValidDotNetZip_ProducesGreenBuildReport()
    {
        var analyzer = CreateAnalyzer();
        var zipBytes = CreateZip(
            ("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />"),
            ("App/Program.cs", "Console.WriteLine(\"Hi\");"),
            ("README.md", "# Homework"));

        var outcome = analyzer.Analyze("hw3.zip", zipBytes.Length, zipBytes);
        var report = new BuildReport(Guid.NewGuid(), Guid.NewGuid(), outcome.DetectedProjectType, outcome.Checks, DateTimeOffset.UtcNow);

        Assert.True(report.IsSuccess);
        Assert.Equal(BuildStatus.Passed, report.Status);
        Assert.Equal(".NET / C#", report.DetectedProjectType);
        Assert.All(report.Checks, c => Assert.True(c.Passed));
    }

    [Fact]
    public void Analyze_ReadmeOnlyArchive_ProducesRedBuildReport()
    {
        var analyzer = CreateAnalyzer();
        var zipBytes = CreateZip(("README.md", "# Only documentation here"));

        var outcome = analyzer.Analyze("only_readme.zip", zipBytes.Length, zipBytes);
        var report = new BuildReport(Guid.NewGuid(), Guid.NewGuid(), outcome.DetectedProjectType, outcome.Checks, DateTimeOffset.UtcNow);

        Assert.False(report.IsSuccess);
        Assert.Equal(BuildStatus.Failed, report.Status);
        Assert.Contains(report.Checks, c => c.RuleCode == "NOT_ONLY_README" && !c.Passed);
    }

    [Fact]
    public void Analyze_ZeroByteFile_ProducesRedBuildReport()
    {
        var analyzer = CreateAnalyzer();

        var outcome = analyzer.Analyze("empty.zip", 0, []);
        var report = new BuildReport(Guid.NewGuid(), Guid.NewGuid(), outcome.DetectedProjectType, outcome.Checks, DateTimeOffset.UtcNow);

        Assert.False(report.IsSuccess);
        Assert.Equal(BuildStatus.Failed, report.Status);
        Assert.Contains(report.Checks, c => c.RuleCode == "NON_EMPTY_ARTIFACT" && !c.Passed);
    }

    [Fact]
    public void Analyze_CorruptedZip_ProducesRedBuildReport()
    {
        var analyzer = CreateAnalyzer();
        var garbage = Encoding.UTF8.GetBytes("not-a-valid-zip-binary-header");

        var outcome = analyzer.Analyze("broken.zip", garbage.Length, garbage);
        var report = new BuildReport(Guid.NewGuid(), Guid.NewGuid(), outcome.DetectedProjectType, outcome.Checks, DateTimeOffset.UtcNow);

        Assert.False(report.IsSuccess);
        Assert.Equal("Corrupted Archive", report.DetectedProjectType);
        Assert.Contains(report.Checks, c => c.RuleCode == "NON_EMPTY_ARTIFACT" && !c.Passed);
    }

    [Fact]
    public void Analyze_ArchiveWithBinFolder_PassesWithCleanArchiveWarning()
    {
        var analyzer = CreateAnalyzer();
        var zipBytes = CreateZip(
            ("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />"),
            ("App/Program.cs", "Console.WriteLine(\"Hi\");"),
            ("App/bin/Debug/App.dll", "compiled-binary"));

        var outcome = analyzer.Analyze("with_bin.zip", zipBytes.Length, zipBytes);
        var report = new BuildReport(Guid.NewGuid(), Guid.NewGuid(), outcome.DetectedProjectType, outcome.Checks, DateTimeOffset.UtcNow);

        Assert.True(report.IsSuccess);
        Assert.Contains(report.Checks, c => c.RuleCode == "CLEAN_ARCHIVE" && !c.Passed && c.Severity == CheckSeverity.Warning);
    }

    private static byte[] CreateZip(params (string Path, string Content)[] files)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, content) in files)
            {
                var entry = archive.CreateEntry(path);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write(content);
            }
        }

        return ms.ToArray();
    }
}
