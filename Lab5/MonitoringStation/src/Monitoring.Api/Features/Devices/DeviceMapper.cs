using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Devices;

public static class DeviceMapper
{
    public static readonly Expression<Func<IoTDevice, DeviceResponse>> Projection =
        item => new DeviceResponse(
            item.Id,
            item.Code,
            item.Model,
            DateTime.SpecifyKind(item.CreatedAtUtc, DateTimeKind.Utc),
            item.RetiredAtUtc.HasValue ? DateTime.SpecifyKind(item.RetiredAtUtc.Value, DateTimeKind.Utc) : null
        );

    private static readonly Func<IoTDevice, DeviceResponse> Map = Projection.Compile();

    public static DeviceResponse ToResponse(this IoTDevice item)
    {
        return Map(item);
    }
}
