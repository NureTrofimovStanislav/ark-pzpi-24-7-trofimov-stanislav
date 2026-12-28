using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Audit;

public static class AuditMapper
{
    public static readonly Expression<Func<AuditEntry, AuditResponse>> Projection =
        item => new AuditResponse(
            item.Id,
            item.ActorId,
            item.Action,
            item.TargetType,
            item.TargetId,
            DateTime.SpecifyKind(item.OccurredAtUtc, DateTimeKind.Utc)
        );
}
