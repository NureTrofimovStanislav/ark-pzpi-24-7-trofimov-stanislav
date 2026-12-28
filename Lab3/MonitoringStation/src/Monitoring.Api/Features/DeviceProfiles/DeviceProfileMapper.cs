using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.DeviceProfiles;

public static class DeviceProfileMapper
{
    public static readonly Expression<Func<DeviceProfile, DeviceProfileResponse>> Projection =
        item => new DeviceProfileResponse(
            item.Id,
            item.DeviceId,
            item.Version,
            DateTime.SpecifyKind(item.RecordedAtUtc, DateTimeKind.Utc),
            item.CalibrationStatus,
            item.CalibrationAtUtc.HasValue ? DateTime.SpecifyKind(item.CalibrationAtUtc.Value, DateTimeKind.Utc) : null,
            item.Notes
        );

    private static readonly Func<DeviceProfile, DeviceProfileResponse> Map = Projection.Compile();

    public static DeviceProfileResponse ToResponse(this DeviceProfile item)
    {
        return Map(item);
    }
}
