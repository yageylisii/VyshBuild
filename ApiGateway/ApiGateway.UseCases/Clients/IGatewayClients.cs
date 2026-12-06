using ApiGateway.UseCases.Contracts;

namespace ApiGateway.UseCases.Clients;

public interface IFileStoringGatewayClient
{
    Task<StoredArtifactDto> UploadFileAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<StoredArtifactDto?> GetFileMetadataAsync(
        Guid artifactId,
        CancellationToken cancellationToken = default);

    Task<ArtifactDownloadDto?> DownloadFileAsync(
        Guid artifactId,
        CancellationToken cancellationToken = default);

    Task<ServiceHealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public interface IFileAnalysisGatewayClient
{
    Task<GatewaySubmissionReportDto> AnalyzeSubmissionAsync(
        string studentName,
        string assignmentId,
        Guid artifactId,
        CancellationToken cancellationToken = default);

    Task<GatewaySubmissionListDto> ListSubmissionsAsync(
        string? assignmentId,
        string? studentName,
        CancellationToken cancellationToken = default);

    Task<GatewaySubmissionReportDto?> GetSubmissionByIdAsync(
        Guid submissionId,
        CancellationToken cancellationToken = default);

    Task<GatewaySubmissionReportDto?> GetReportByIdAsync(
        Guid reportId,
        CancellationToken cancellationToken = default);

    Task<GatewayAssignmentReportsDto> GetAssignmentReportsAsync(
        string assignmentId,
        bool latestOnly,
        CancellationToken cancellationToken = default);

    Task<ServiceHealthStatusDto> CheckHealthAsync(CancellationToken cancellationToken = default);
}
