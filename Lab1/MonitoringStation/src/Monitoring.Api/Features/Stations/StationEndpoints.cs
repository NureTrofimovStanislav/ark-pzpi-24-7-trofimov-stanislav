using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Stations;

public static class StationEndpoints
{
    public static void MapStationEndpoints(
        this WebApplication app
    )
    {
        var stations = app
            .MapGroup("/api/stations")
            .WithTags("Stations");

        stations.MapGet("/", StationHandlers.GetAllAsync)
            .Produces<List<StationResponse>>(200);

        stations.MapGet("/{id:long}", StationHandlers.GetByIdAsync)
            .Produces<StationResponse>(200)
            .ProducesProblem(404);

        stations.MapPost("/", StationHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.Administrator)
            .Produces<StationResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(409);
    }
}
