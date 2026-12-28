using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Readiness;

public static class AssessmentEvidenceMapper
{
    public static readonly Expression<Func<AssessmentReason, AssessmentReasonResponse>> ReasonsProjection =
        item => new AssessmentReasonResponse(
            item.AssessmentId,
            item.ReasonCode,
            item.Details
        );

    public static readonly Expression<Func<AssessmentComponent, AssessmentComponentResponse>> ComponentsProjection =
        item => new AssessmentComponentResponse(
            item.AssessmentId,
            item.ComponentTypeId,
            item.RequiredQuantity,
            item.ActualQuantity
        );

    public static readonly Expression<Func<AssessmentTelemetry, AssessmentTelemetryResponse>> TelemetryProjection =
        item => new AssessmentTelemetryResponse(
            item.AssessmentId,
            item.TelemetryId
        );

    public static readonly Expression<Func<AssessmentDefect, AssessmentDefectResponse>> DefectsProjection =
        item => new AssessmentDefectResponse(
            item.AssessmentId,
            item.DefectId,
            item.WasBlocking
        );
}
