using System.Globalization;
using Monitoring.Data;

namespace Monitoring.Api.Features.Auth;

public static class UserAudit
{
    public static void Add(MonitoringDbContext db, long? actorId, long userId, string action, string? details = null)
    {
        db.Audit.Add(new AuditEntry
        {
            ActorId = actorId,
            Action = action,
            TargetType = "AppUser",
            TargetId = userId.ToString(CultureInfo.InvariantCulture),
            OccurredAtUtc = DateTime.UtcNow,
            Details = details
        });
    }
}
