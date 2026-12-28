using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Inspections;

public static class InspectionEvidenceMapper
{
    public static readonly Expression<Func<InspectionCheck, InspectionCheckResponse>> CheckProjection =
        check => new InspectionCheckResponse(
            check.InspectionId,
            check.CheckType,
            check.Result,
            check.Note
        );

    public static readonly Expression<Func<InspectionComponent, InspectionComponentResponse>> ComponentProjection =
        component => new InspectionComponentResponse(
            component.InspectionId,
            component.ComponentTypeId,
            component.RequiredQuantity,
            component.ActualQuantity
        );
}
