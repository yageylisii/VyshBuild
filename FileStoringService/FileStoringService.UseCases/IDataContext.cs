using FileStoringService.Models;

namespace FileStoringService.UseCases;

public interface IDataContext
{
    IQueryable<StoredFile> StoredFiles { get; }

    Task SaveFileAsync(StoredFile file, CancellationToken cancellationToken);
}
