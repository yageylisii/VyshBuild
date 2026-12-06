using System.Text;
using ApiGateway.UseCases.Clients;
using ApiGateway.UseCases.Contracts;
using ApiGateway.UseCases.Exceptions;
using ApiGateway.UseCases.Submissions.ReanalyzeSubmission;
using ApiGateway.UseCases.Submissions.SubmitHomework;
using FileStoringService.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace VyshBuild.Tests;

public sealed class GatewayOrchestrationAndStorageTests
{
    [Fact]
    public async Task SubmitHomework_StoreAndAnalyzeAvailable_OrchestratesEndToEnd()
    {
        var storeClient = Substitute.For<IFileStoringGatewayClient>();
        var analysisClient = Substitute.For<IFileAnalysisGatewayClient>();

        var artifactId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var reportId = Guid.NewGuid();

        storeClient
            .UploadFileAsync(Arg.Any<Stream>(), "ДЗ_финал.zip", "application/zip", Arg.Any<CancellationToken>())
            .Returns(new StoredArtifactDto(artifactId, "ДЗ_финал.zip", "application/zip", 512, new string('a', 64), DateTimeOffset.UtcNow));

        analysisClient
            .AnalyzeSubmissionAsync("Петров Пётр", "hw-3", artifactId, Arg.Any<CancellationToken>())
            .Returns(new GatewaySubmissionReportDto(
                SubmissionId: submissionId,
                ReportId: reportId,
                StudentName: "Петров Пётр",
                AssignmentId: "hw-3",
                AttemptNumber: 1,
                ArtifactId: artifactId,
                FileName: "ДЗ_финал.zip",
                FileSizeBytes: 512,
                SubmittedAt: DateTimeOffset.UtcNow,
                Status: "Passed",
                IsSuccess: true,
                DetectedProjectType: ".NET / C#",
                Summary: "OK",
                AnalyzedAt: DateTimeOffset.UtcNow,
                Checks: []));

        var handler = new SubmitHomeworkRequestHandler(storeClient, analysisClient);
        using var stream = new MemoryStream([1, 2, 3]);

        var response = await handler.HandleAsync(new SubmitHomeworkRequest(
            " Петров Пётр ", " hw-3 ", stream, "ДЗ_финал.zip", "application/zip"));

        Assert.True(response.Submission.IsSuccess);
        Assert.Equal(artifactId, response.Submission.ArtifactId);
        Assert.Equal($"/reports/{reportId}/card", response.ReportCardUrl);
        Assert.Equal($"/files/{artifactId}/download", response.DownloadArtifactUrl);
    }

    [Fact]
    public async Task SubmitHomework_AnalysisUnavailableAfterStore_PreservesSavedArtifactIdInException()
    {
        var storeClient = Substitute.For<IFileStoringGatewayClient>();
        var analysisClient = Substitute.For<IFileAnalysisGatewayClient>();

        var savedArtifactId = Guid.NewGuid();
        storeClient
            .UploadFileAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredArtifactDto(savedArtifactId, "work.zip", "application/zip", 100, new string('b', 64), DateTimeOffset.UtcNow));

        analysisClient
            .AnalyzeSubmissionAsync(Arg.Any<string>(), Arg.Any<string>(), savedArtifactId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new DownstreamServiceUnavailableException("FileAnalysisService", "Connection refused"));

        var handler = new SubmitHomeworkRequestHandler(storeClient, analysisClient);
        using var stream = new MemoryStream([1, 2, 3]);

        var ex = await Assert.ThrowsAsync<DownstreamServiceUnavailableException>(() =>
            handler.HandleAsync(new SubmitHomeworkRequest("Сидоров", "hw-3", stream, "work.zip", "application/zip")));

        Assert.Equal("FileAnalysisService", ex.TargetService);
        Assert.Equal(savedArtifactId, ex.SavedArtifactId);
    }

    [Fact]
    public async Task LocalFileBinaryStorage_SavesAndReadsContentWithSha256()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"vyshbuild_test_{Guid.NewGuid():N}");
        try
        {
            var storage = new LocalFileBinaryStorage(
                Options.Create(new FileStorageOptions { RootPath = tempDir }),
                NullLogger<LocalFileBinaryStorage>.Instance);
            var payload = Encoding.UTF8.GetBytes("hello vyshbuild");

            using var input = new MemoryStream(payload);
            var saved = await storage.SaveAsync(input, "solution.py");

            Assert.Equal(payload.Length, saved.SizeBytes);
            Assert.Equal(64, saved.Sha256Hash.Length);

            await using var readStream = await storage.OpenReadAsync(saved.StorageKey);
            Assert.NotNull(readStream);

            using var reader = new StreamReader(readStream!);
            Assert.Equal("hello vyshbuild", await reader.ReadToEndAsync());
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Theory]
    [InlineData(257, 4, "studentName")]
    [InlineData(10, 129, "assignmentId")]
    public async Task SubmissionRequests_RejectOverlongFieldsBeforeCallingServices(
        int studentNameLength, int assignmentIdLength, string invalidField)
    {
        var storeClient = Substitute.For<IFileStoringGatewayClient>();
        var analysisClient = Substitute.For<IFileAnalysisGatewayClient>();
        var submit = new SubmitHomeworkRequestHandler(storeClient, analysisClient);
        var reanalyze = new ReanalyzeSubmissionRequestHandler(analysisClient);
        var studentName = new string('S', studentNameLength);
        var assignmentId = new string('A', assignmentIdLength);
        using var content = new MemoryStream([1]);

        var submitError = await Assert.ThrowsAsync<ArgumentException>(() => submit.HandleAsync(
            new SubmitHomeworkRequest(studentName, assignmentId, content, "work.zip", "application/zip")));
        var retryError = await Assert.ThrowsAsync<ArgumentException>(() => reanalyze.HandleAsync(
            new ReanalyzeSubmissionRequest(studentName, assignmentId, Guid.NewGuid())));

        Assert.Contains(invalidField, submitError.Message);
        Assert.Contains(invalidField, retryError.Message);
        Assert.Empty(storeClient.ReceivedCalls());
        Assert.Empty(analysisClient.ReceivedCalls());
    }
}
