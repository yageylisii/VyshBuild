using FileAnalysisService.Models;
using FileAnalysisService.UseCases;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Infrastructure.Data;

internal sealed class FileAnalysisDbContext(DbContextOptions<FileAnalysisDbContext> options)
    : DbContext(options), IDataContext
{
    IQueryable<Submission> IDataContext.Submissions => Set<Submission>();
    IQueryable<BuildReport> IDataContext.BuildReports => Set<BuildReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Submission>(builder =>
        {
            builder.HasKey(s => s.Id);
            builder.ToTable("Submissions");

            builder.Property(s => s.StudentName)
                .HasMaxLength(Submission.MaxStudentNameLength)
                .IsRequired();

            builder.Property(s => s.AssignmentId)
                .HasConversion(id => id.Value, value => new AssignmentId(value))
                .HasMaxLength(128)
                .IsRequired();

            builder.Property(s => s.ArtifactId)
                .IsRequired();

            builder.Property(s => s.FileName)
                .HasMaxLength(512)
                .IsRequired();

            builder.Property(s => s.FileSizeBytes)
                .IsRequired();

            builder.Property(s => s.AttemptNumber)
                .IsRequired();

            builder.Property(s => s.SubmittedAt)
                .IsRequired();

            builder.HasIndex(s => new { s.AssignmentId, s.StudentName });
        });

        modelBuilder.Entity<BuildReport>(builder =>
        {
            builder.HasKey(r => r.Id);
            builder.ToTable("BuildReports");

            builder.Property(r => r.SubmissionId)
                .IsRequired();

            builder.HasOne<Submission>()
                .WithOne()
                .HasForeignKey<BuildReport>(r => r.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            builder.Property(r => r.IsSuccess)
                .IsRequired();

            builder.Property(r => r.DetectedProjectType)
                .HasMaxLength(128)
                .IsRequired();

            builder.Property(r => r.Summary)
                .HasMaxLength(2000)
                .IsRequired();

            builder.Property(r => r.AnalyzedAt)
                .IsRequired();

            builder.OwnsMany(r => r.Checks, checkBuilder =>
            {
                checkBuilder.ToTable("BuildReportChecks");
                checkBuilder.WithOwner().HasForeignKey("BuildReportId");

                checkBuilder.Property<int>("Id");
                checkBuilder.HasKey("Id");

                checkBuilder.Property(c => c.RuleCode)
                    .HasMaxLength(64)
                    .IsRequired();

                checkBuilder.Property(c => c.RuleName)
                    .HasMaxLength(256)
                    .IsRequired();

                checkBuilder.Property(c => c.Passed)
                    .IsRequired();

                checkBuilder.Property(c => c.Severity)
                    .HasConversion<string>()
                    .HasMaxLength(32)
                    .IsRequired();

                checkBuilder.Property(c => c.Message)
                    .HasMaxLength(1024)
                    .IsRequired();
            });

            builder.Navigation(r => r.Checks)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
