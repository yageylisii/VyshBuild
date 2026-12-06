namespace FileAnalysisService.UseCases.Exceptions;

public sealed class ArtifactNotFoundException(Guid artifactId)
    : Exception($"Artifact '{artifactId}' was not found in File Storing Service.")
{
    public Guid ArtifactId { get; } = artifactId;
}

public sealed class ExternalServiceUnavailableException(string serviceName, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string ServiceName { get; } = serviceName;
}
