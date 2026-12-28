using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.DeviceProfiles;

public static class DeviceCapabilityMapper
{
    public static readonly Expression<Func<DeviceCapability, DeviceCapabilityResponse>> Projection =
        capability => new DeviceCapabilityResponse(
            capability.ProfileId,
            capability.MeasurementKind,
            capability.SensorDescription,
            capability.Unit,
            capability.RangeMin,
            capability.RangeMax,
            capability.DeclaredAccuracy,
            capability.AccuracyUnit,
            capability.AccuracyBasis,
            capability.DemonstrationOnly
        );
}
