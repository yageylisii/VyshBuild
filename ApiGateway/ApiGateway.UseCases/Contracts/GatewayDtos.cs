namespace ApiGateway.UseCases.Contracts;

public sealed record StoredArtifactDto(
    Guid ArtifactId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset UploadedAt
);

public sealed record ArtifactDownloadDto(
    Stream Content,
    string FileName,
    string ContentType
);

public sealed record GatewayBuildCheckItemDto(
    string RuleCode,
    string RuleName,
    bool Passed,
    string Severity,
    string Message
);

public sealed record GatewaySubmissionReportDto(
    Guid SubmissionId,
    Guid ReportId,
    string StudentName,
    string AssignmentId,
    int AttemptNumber,
    Guid ArtifactId,
    string FileName,
    long FileSizeBytes,
    DateTimeOffset SubmittedAt,
    string Status,
    bool IsSuccess,
    string DetectedProjectType,
    string Summary,
    DateTimeOffset AnalyzedAt,
    IReadOnlyList<GatewayBuildCheckItemDto> Checks
);

public sealed record GatewaySubmissionListDto(
    IReadOnlyList<GatewaySubmissionReportDto> Submissions
);

public sealed record GatewayAssignmentReportItemDto(
    Guid SubmissionId,
    Guid ReportId,
    string StudentName,
    int AttemptNumber,
    Guid ArtifactId,
    string FileName,
    long FileSizeBytes,
    string Status,
    bool IsSuccess,
    string DetectedProjectType,
    string Summary,
    DateTimeOffset SubmittedAt
);

public sealed record GatewayAssignmentReportsDto(
    string AssignmentId,
    bool LatestOnly,
    int TotalSubmissions,
    int UniqueStudents,
    int PassedBuilds,
    int FailedBuilds,
    IReadOnlyList<GatewayAssignmentReportItemDto> Reports
);

public sealed record ServiceHealthStatusDto(
    string Service,
    bool IsAvailable,
    string Status,
    string? Details = null
);
