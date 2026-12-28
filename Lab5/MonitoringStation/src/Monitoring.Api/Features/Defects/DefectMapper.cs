using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Defects;

public static class DefectMapper
{
    public static readonly Expression<Func<Defect, DefectResponse>> Projection =
        item => new DefectResponse(
            item.Id,
            item.StationId,
            item.InspectionId,
            item.ComponentTypeId,
            item.Description,
            item.IsBlocking,
            DateTime.SpecifyKind(item.ReportedAtUtc, DateTimeKind.Utc),
            item.ClosedAtUtc.HasValue ? DateTime.SpecifyKind(item.ClosedAtUtc.Value, DateTimeKind.Utc) : null,
            item.ClosureReason,
            item.ReportedById,
            item.ClosedById
        );

    private static readonly Func<Defect, DefectResponse> Map = Projection.Compile();

    public static DefectResponse ToResponse(this Defect item)
    {
        return Map(item);
    }
}
