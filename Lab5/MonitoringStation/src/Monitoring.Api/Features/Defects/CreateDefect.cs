namespace Monitoring.Api.Features.Defects;

public sealed record CreateDefect(
    long StationId,
    long? InspectionId,
    long? ComponentTypeId,
    string? Description,
    bool? IsBlocking,
    long ReportedById
);
