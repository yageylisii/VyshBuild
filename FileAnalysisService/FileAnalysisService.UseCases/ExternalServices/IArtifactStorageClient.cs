namespace FileAnalysisService.UseCases.ExternalServices;

public sealed record FetchedArtifact(
    Guid ArtifactId,
    string FileName,
    string ContentType,
    long SizeBytes,
    byte[] Content
);

public interface IArtifactStorageClient
{
    Task<FetchedArtifact?> GetArtifactAsync(Guid artifactId, CancellationToken cancellationToken = default);
}
