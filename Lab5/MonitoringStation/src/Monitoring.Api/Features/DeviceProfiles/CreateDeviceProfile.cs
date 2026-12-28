namespace Monitoring.Api.Features.DeviceProfiles;

public sealed record CreateDeviceProfile(
    long DeviceId,
    int Version,
    string? CalibrationStatus,
    DateTime? CalibrationAtUtc,
    string? Notes,
    List<DeviceCapabilityInput?>? Capabilities
);

public sealed record DeviceCapabilityInput(
    string? MeasurementKind,
    string? SensorDescription,
    string? Unit,
    double? RangeMin,
    double? RangeMax,
    double? DeclaredAccuracy,
    string? AccuracyUnit,
    string? AccuracyBasis,
    bool? DemonstrationOnly
);
