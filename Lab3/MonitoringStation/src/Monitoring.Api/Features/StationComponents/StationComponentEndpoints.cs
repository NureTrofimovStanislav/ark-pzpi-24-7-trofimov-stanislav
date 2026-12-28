using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.StationComponents;

public static class StationComponentEndpoints
{
    public static void MapStationComponentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/stations/{stationId:long}/components")
            .WithTags("StationComponents");

        group.MapGet("/", StationComponentHandlers.GetAllAsync)
            .Produces<List<StationComponentResponse>>(200)
            .ProducesProblem(404);

        group.MapGet("/{componentTypeId:long}", StationComponentHandlers.GetAsync)
            .Produces<StationComponentResponse>(200)
            .ProducesProblem(404);

        group.MapPut("/{componentTypeId:long}", StationComponentHandlers.SetAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite)
            .Produces<StationComponentResponse>(200)
            .Produces<StationComponentResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(503);
    }
}
