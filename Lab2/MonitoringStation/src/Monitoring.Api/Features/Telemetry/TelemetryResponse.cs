namespace Monitoring.Api.Features.Telemetry;

public sealed record TelemetryResponse(
    long Id,
    long AssignmentId,
    long DeviceId,
    long ProfileId,
    string EventId,
    DateTime ObservedAtUtc,
    DateTime ReceivedAtUtc,
    double? TemperatureC,
    double? VoltageV,
    bool? EnclosureOpen,
    bool? SelfTestPassed,
    string QualityCode,
    string? QualityNote
);
