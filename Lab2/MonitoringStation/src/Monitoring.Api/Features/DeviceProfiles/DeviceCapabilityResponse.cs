namespace Monitoring.Api.Features.DeviceProfiles;

public sealed record DeviceCapabilityResponse(
    long ProfileId,
    string MeasurementKind,
    string? SensorDescription,
    string Unit,
    double? RangeMin,
    double? RangeMax,
    double? DeclaredAccuracy,
    string? AccuracyUnit,
    string? AccuracyBasis,
    bool DemonstrationOnly
);
