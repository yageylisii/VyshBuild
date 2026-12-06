using FileStoringService.Models;
using FileStoringService.UseCases;
using FileStoringService.UseCases.Storage;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Infrastructure.Data;

internal sealed class FileStoringDbContext(DbContextOptions<FileStoringDbContext> options)
    : DbContext(options), IDataContext
{
    IQueryable<StoredFile> IDataContext.StoredFiles => Set<StoredFile>();

    async Task IDataContext.SaveFileAsync(StoredFile file, CancellationToken cancellationToken)
    {
        var commitStarted = false;
        try
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            Add(file);
            await SaveChangesAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            // при потере соединения во время фиксации запись в базе может сохраниться
            commitStarted = true;
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex) when (!commitStarted)
        {
            throw new FileMetadataNotSavedException(ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredFile>(builder =>
        {
            builder.HasKey(f => f.Id);
            builder.ToTable("StoredFiles");

            builder.Property(f => f.OriginalFileName)
                .HasMaxLength(StoredFile.MaxFileNameLength)
                .IsRequired();

            builder.Property(f => f.ContentType)
                .HasMaxLength(StoredFile.MaxContentTypeLength)
                .IsRequired();

            builder.Property(f => f.SizeBytes)
                .IsRequired();

            builder.Property(f => f.Hash)
                .HasConversion(hash => hash.Value, value => new FileHash(value))
                .HasMaxLength(64)
                .IsRequired();

            builder.Property(f => f.StorageKey)
                .HasMaxLength(512)
                .IsRequired();

            builder.Property(f => f.UploadedAt)
                .IsRequired();
        });
    }
}
