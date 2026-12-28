namespace Monitoring.Api.Features.Telemetry;

public sealed record CreateTelemetry(
    long AssignmentId,
    long DeviceId,
    long ProfileId,
    string? EventId,
    DateTime? ObservedAtUtc,
    double? TemperatureC,
    double? VoltageV,
    bool? EnclosureOpen,
    bool? SelfTestPassed,
    string? QualityCode,
    string? QualityNote
);
