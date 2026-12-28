namespace Monitoring.Api.Features.Inspections;

public sealed record InspectionCheckResponse(
    long InspectionId,
    string CheckType,
    string Result,
    string? Note
);

public sealed record InspectionComponentResponse(
    long InspectionId,
    long ComponentTypeId,
    int RequiredQuantity,
    int ActualQuantity
);
