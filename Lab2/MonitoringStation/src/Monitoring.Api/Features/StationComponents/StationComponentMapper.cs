using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.StationComponents;

public static class StationComponentMapper
{
    public static readonly Expression<Func<StationComponent, StationComponentResponse>> Projection =
        item => new(item.StationId, item.ComponentTypeId, item.RequiredQuantity, item.ActualQuantity);
}
