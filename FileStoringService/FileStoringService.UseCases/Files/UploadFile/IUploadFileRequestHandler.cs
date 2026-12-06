namespace FileStoringService.UseCases.Files.UploadFile;

public sealed record UploadFileRequest(
    Stream Content,
    string FileName,
    string ContentType
);

public sealed record UploadFileResponse(
    Guid ArtifactId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset UploadedAt
);

public interface IUploadFileRequestHandler
{
    Task<UploadFileResponse> HandleAsync(UploadFileRequest request, CancellationToken cancellationToken = default);
}
