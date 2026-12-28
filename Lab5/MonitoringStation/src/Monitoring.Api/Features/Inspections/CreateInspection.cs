namespace Monitoring.Api.Features.Inspections;

public sealed record CreateInspection(
    long StationId,
    long InspectorId,
    DateTime? InspectedAtUtc,
    string? Status,
    string? Notes,
    List<InspectionCheckInput?>? Checks,
    List<InspectionComponentInput?>? Components
);

public sealed record InspectionCheckInput(string? CheckType, string? Result, string? Note);

public sealed record InspectionComponentInput(
    long ComponentTypeId,
    int? RequiredQuantity,
    int? ActualQuantity
);
