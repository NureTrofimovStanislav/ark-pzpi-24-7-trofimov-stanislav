using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Stations;

public static class StationMapper
{
    public static readonly Expression<Func<Station, StationResponse>>
        Projection = station => new StationResponse(
            station.Id,
            station.Code,
            station.Name,
            station.Location,
            station.CreatedAtUtc,
            station.RetiredAtUtc
        );

    private static readonly Func<Station, StationResponse>
        Map = Projection.Compile();

    public static StationResponse ToResponse(
        this Station station
    )
    {
        return Map(station);
    }
}
