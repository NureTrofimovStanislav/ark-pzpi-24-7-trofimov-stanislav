using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Inspections;

public static class InspectionEndpoints
{
    public static void MapInspectionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/inspections").WithTags("Inspections");

        group.MapGet("/", InspectionHandlers.GetAllAsync)
            .Produces<List<InspectionResponse>>(200);

        group.MapGet("/{id:long}", InspectionHandlers.GetByIdAsync)
            .Produces<InspectionResponse>(200)
            .ProducesProblem(404);

        group.MapPost("/", InspectionHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite)
            .Produces<InspectionResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(404);

        group.MapGet("/{id:long}/checks", InspectionHandlers.GetChecksAsync)
            .Produces<List<InspectionCheckResponse>>(200)
            .ProducesProblem(404);

        group.MapPost("/{id:long}/checks", InspectionLifecycleHandlers.AddCheckAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite);

        group.MapPost("/{id:long}/complete", InspectionLifecycleHandlers.CompleteAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite);

        group.MapGet("/{id:long}/components", InspectionHandlers.GetComponentsAsync)
            .Produces<List<InspectionComponentResponse>>(200)
            .ProducesProblem(404);
    }
}
