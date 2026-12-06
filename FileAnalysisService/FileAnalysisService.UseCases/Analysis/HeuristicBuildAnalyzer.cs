namespace FileAnalysisService.UseCases.Analysis;

internal sealed class HeuristicBuildAnalyzer(
    IArtifactInspector inspector,
    IEnumerable<IBuildCheckRule> rules) : IBuildAnalyzer
{
    public BuildAnalysisOutcome Analyze(string fileName, long sizeBytes, byte[] content)
    {
        var context = inspector.Inspect(fileName, sizeBytes, content);
        var checkResults = rules.Select(rule => rule.Evaluate(context)).ToList();

        return new BuildAnalysisOutcome(context.DetectedProjectType, checkResults);
    }
}
