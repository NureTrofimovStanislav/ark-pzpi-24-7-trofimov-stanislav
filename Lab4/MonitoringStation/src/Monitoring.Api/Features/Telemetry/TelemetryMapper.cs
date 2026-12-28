using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Telemetry;

public static class TelemetryMapper
{
    public static readonly Expression<Func<Monitoring.Data.Telemetry, TelemetryResponse>> Projection =
        item => new TelemetryResponse(
            item.Id,
            item.AssignmentId,
            item.DeviceId,
            item.ProfileId,
            item.EventId,
            DateTime.SpecifyKind(item.ObservedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(item.ReceivedAtUtc, DateTimeKind.Utc),
            item.TemperatureC,
            item.VoltageV,
            item.EnclosureOpen,
            item.SelfTestPassed,
            item.QualityCode,
            item.QualityNote
        );
}
