namespace ApiGateway.UseCases.Exceptions;

public sealed class DownstreamServiceUnavailableException(
    string targetService,
    string message,
    Guid? savedArtifactId = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    public string TargetService { get; } = targetService;
    public Guid? SavedArtifactId { get; } = savedArtifactId;
}

public sealed class DownstreamNotFoundException(string targetService, string message)
    : Exception(message)
{
    public string TargetService { get; } = targetService;
}

public sealed class DownstreamBadRequestException(string targetService, string message)
    : Exception(message)
{
    public string TargetService { get; } = targetService;
}
