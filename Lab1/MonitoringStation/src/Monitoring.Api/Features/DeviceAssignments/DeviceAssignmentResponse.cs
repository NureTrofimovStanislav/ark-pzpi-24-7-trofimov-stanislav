namespace Monitoring.Api.Features.DeviceAssignments;

public sealed record DeviceAssignmentResponse(
    long Id,
    long StationId,
    long DeviceId,
    DateTime StartedAtUtc,
    DateTime? EndedAtUtc
);
