using FileStoringService.Infrastructure.Storage;
using FileStoringService.Models;
using FileStoringService.UseCases;
using FileStoringService.UseCases.Files.UploadFile;
using FileStoringService.UseCases.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace VyshBuild.Tests;

public sealed class FileUploadFailureTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"vyshbuild_test_{Guid.NewGuid():N}");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Upload_CleansFileOnlyWhenMetadataDefinitelyWasNotSaved(bool failedBeforeCommit)
    {
        var db = Substitute.For<IDataContext>();
        var storage = CreateStorage();
        var failure = new IOException("Database connection lost");
        Exception expectedError = failedBeforeCommit ? new FileMetadataNotSavedException(failure) : failure;
        db.SaveFileAsync(Arg.Any<StoredFile>(), Arg.Any<CancellationToken>()).ThrowsAsync(expectedError);
        var handler = new UploadFileRequestHandler(db, storage, TimeProvider.System);
        using var content = new MemoryStream([1, 2, 3]);

        var error = await Record.ExceptionAsync(() => handler.HandleAsync(
            new UploadFileRequest(content, "file.zip", "application/zip")));

        Assert.Same(expectedError, error);
        Assert.Equal(failedBeforeCommit ? 0 : 1, Directory.GetFiles(_directory).Length);
    }

    [Fact]
    public async Task SaveAsync_InterruptedReadRemovesTemporaryFile()
    {
        var storage = CreateStorage();
        using var content = new InterruptedStream();

        await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(content, "file.zip"));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private LocalFileBinaryStorage CreateStorage() => new(
        Options.Create(new FileStorageOptions { RootPath = _directory }),
        NullLogger<LocalFileBinaryStorage>.Instance);

    private sealed class InterruptedStream() : MemoryStream(new byte[] { 1, 2, 3 })
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return Position < Length
                ? base.ReadAsync(buffer, cancellationToken)
                : ValueTask.FromException<int>(new IOException("Upload interrupted"));
        }
    }
}
