namespace Monitoring.Api.Features.Readiness;

public sealed record ReadinessResponse(
    long Id,
    long StationId,
    DateTime AssessedAtUtc,
    string Outcome,
    string RuleVersion,
    long? InspectionId
);
