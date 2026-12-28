namespace Monitoring.Api.Features.Admission;

public sealed record AdmissionResponse(
    long Id,
    long StationId,
    long AssessmentId,
    long DecidedById,
    string Decision,
    string Reason,
    DateTime DecidedAtUtc
);
