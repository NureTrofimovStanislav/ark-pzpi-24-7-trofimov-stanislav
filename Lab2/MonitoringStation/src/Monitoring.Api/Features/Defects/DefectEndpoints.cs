using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Defects;

public static class DefectEndpoints
{
    public static void MapDefectEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/defects").WithTags("Defects");

        group.MapGet("/", DefectHandlers.GetAllAsync)
            .Produces<List<DefectResponse>>(200);

        group.MapGet("/{id:long}", DefectHandlers.GetByIdAsync)
            .Produces<DefectResponse>(200)
            .ProducesProblem(404);

        group.MapPost("/", DefectHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite)
            .Produces<DefectResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);

        group.MapPost("/{id:long}/close", DefectClosureHandler.CloseAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite);

    }
}
