namespace Monitoring.Api.Features.Inspections;

public sealed record InspectionResponse(
    long Id,
    long StationId,
    long InspectorId,
    DateTime InspectedAtUtc,
    DateTime RecordedAtUtc,
    string Status,
    string? Notes
);
