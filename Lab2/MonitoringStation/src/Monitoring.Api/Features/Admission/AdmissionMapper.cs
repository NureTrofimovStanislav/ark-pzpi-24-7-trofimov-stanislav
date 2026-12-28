using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Admission;

public static class AdmissionMapper
{
    public static readonly Expression<Func<AdmissionDecision, AdmissionResponse>> Projection =
        item => new AdmissionResponse(
            item.Id,
            item.StationId,
            item.AssessmentId,
            item.DecidedById,
            item.Decision,
            item.Reason,
            DateTime.SpecifyKind(item.DecidedAtUtc, DateTimeKind.Utc)
        );
}
