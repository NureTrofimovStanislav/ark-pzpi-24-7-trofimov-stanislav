using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Inspections;

public static class InspectionMapper
{
    public static readonly Expression<Func<Inspection, InspectionResponse>> Projection =
        item => new InspectionResponse(
            item.Id,
            item.StationId,
            item.InspectorId,
            DateTime.SpecifyKind(item.InspectedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(item.RecordedAtUtc, DateTimeKind.Utc),
            item.Status,
            item.Notes
        );

    private static readonly Func<Inspection, InspectionResponse> Map = Projection.Compile();

    public static InspectionResponse ToResponse(this Inspection item)
    {
        return Map(item);
    }
}
