namespace Monitoring.Api.Features.DeviceProfiles;

public sealed record DeviceProfileResponse(
    long Id,
    long DeviceId,
    int Version,
    DateTime RecordedAtUtc,
    string CalibrationStatus,
    DateTime? CalibrationAtUtc,
    string? Notes
);
