namespace Monitoring.Api.Features.Readiness;

public sealed record AssessmentReasonResponse(
    long AssessmentId,
    string ReasonCode,
    string? Details
);

public sealed record AssessmentComponentResponse(
    long AssessmentId,
    long ComponentTypeId,
    int RequiredQuantity,
    int ActualQuantity
);

public sealed record AssessmentTelemetryResponse(
    long AssessmentId,
    long TelemetryId
);

public sealed record AssessmentDefectResponse(
    long AssessmentId,
    long DefectId,
    bool WasBlocking
);
