using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Readiness;

public static class ReadinessMapper
{
    public static readonly Expression<Func<ReadinessAssessment, ReadinessResponse>> Projection =
        item => new ReadinessResponse(
            item.Id,
            item.StationId,
            DateTime.SpecifyKind(item.AssessedAtUtc, DateTimeKind.Utc),
            item.Outcome,
            item.RuleVersion,
            item.InspectionId
        );
}
