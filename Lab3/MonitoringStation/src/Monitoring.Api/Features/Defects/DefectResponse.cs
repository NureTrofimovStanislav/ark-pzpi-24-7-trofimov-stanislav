namespace Monitoring.Api.Features.Defects;

public sealed record DefectResponse(
    long Id,
    long StationId,
    long? InspectionId,
    long? ComponentTypeId,
    string Description,
    bool IsBlocking,
    DateTime ReportedAtUtc,
    DateTime? ClosedAtUtc,
    string? ClosureReason,
    long ReportedById,
    long? ClosedById
);
