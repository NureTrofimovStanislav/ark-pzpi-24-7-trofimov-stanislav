namespace Monitoring.IoT.Client;

public sealed record TelemetryEvent(
    long AssignmentId,
    long DeviceId,
    long ProfileId,
    string EventId,
    DateTime ObservedAtUtc,
    double? TemperatureC,
    double? VoltageV,
    bool? EnclosureOpen,
    bool SelfTestPassed,
    string QualityCode,
    string QualityNote
)
{
    public static TelemetryEvent Create(ClientSettings settings, ProcessedMeasurements data, DateTime observedAtUtc)
    {
        return new TelemetryEvent(
            settings.AssignmentId,
            settings.DeviceId,
            settings.ProfileId,
            Guid.NewGuid().ToString("N"),
            observedAtUtc,
            data.TemperatureC,
            data.VoltageV,
            data.EnclosureOpen,
            data.SelfTestPassed,
            data.QualityCode,
            data.QualityNote
        );
    }
}
