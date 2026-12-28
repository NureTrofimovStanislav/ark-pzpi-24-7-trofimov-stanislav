using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.DeviceAssignments;

public static class DeviceAssignmentMapper
{
    public static readonly Expression<Func<DeviceAssignment, DeviceAssignmentResponse>> Projection =
        item => new DeviceAssignmentResponse(
            item.Id,
            item.StationId,
            item.DeviceId,
            DateTime.SpecifyKind(item.StartedAtUtc, DateTimeKind.Utc),
            item.EndedAtUtc.HasValue ? DateTime.SpecifyKind(item.EndedAtUtc.Value, DateTimeKind.Utc) : null
        );

    private static readonly Func<DeviceAssignment, DeviceAssignmentResponse> Map = Projection.Compile();

    public static DeviceAssignmentResponse ToResponse(this DeviceAssignment item)
    {
        return Map(item);
    }
}
