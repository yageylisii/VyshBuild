using FileStoringService.Models;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.UseCases.Files.GetFileMetadata;

public sealed record GetFileMetadataRequest(Guid ArtifactId);

public sealed record GetFileMetadataResponse(
    Guid ArtifactId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset UploadedAt
);

public interface IGetFileMetadataRequestHandler
{
    Task<GetFileMetadataResponse?> HandleAsync(GetFileMetadataRequest request, CancellationToken cancellationToken = default);
}

internal sealed class GetFileMetadataRequestHandler(IDataContext db) : IGetFileMetadataRequestHandler
{
    public async Task<GetFileMetadataResponse?> HandleAsync(GetFileMetadataRequest request, CancellationToken cancellationToken = default)
    {
        var file = await db.StoredFiles.SingleOrDefaultAsync(f => f.Id == request.ArtifactId, cancellationToken);
        if (file is null)
            return null;

        return new GetFileMetadataResponse(
            file.Id,
            file.OriginalFileName,
            file.ContentType,
            file.SizeBytes,
            file.Hash.Value,
            file.UploadedAt);
    }
}
