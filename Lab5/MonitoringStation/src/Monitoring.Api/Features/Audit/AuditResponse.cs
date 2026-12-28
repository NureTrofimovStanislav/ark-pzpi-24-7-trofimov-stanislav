namespace Monitoring.Api.Features.Audit;

public sealed record AuditResponse(
    long Id,
    long? ActorId,
    string Action,
    string TargetType,
    string TargetId,
    DateTime OccurredAtUtc
);
