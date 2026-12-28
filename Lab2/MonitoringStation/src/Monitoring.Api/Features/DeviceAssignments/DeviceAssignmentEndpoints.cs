using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.DeviceAssignments;

public static class DeviceAssignmentEndpoints
{
    public static void MapDeviceAssignmentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/device-assignments").WithTags("DeviceAssignments");

        group.MapGet("/", DeviceAssignmentHandlers.GetAllAsync)
            .Produces<List<DeviceAssignmentResponse>>(200);

        group.MapGet("/{id:long}", DeviceAssignmentHandlers.GetByIdAsync)
            .Produces<DeviceAssignmentResponse>(200)
            .ProducesProblem(404);

        group.MapPost("/", DeviceAssignmentHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite)
            .Produces<DeviceAssignmentResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);

        group.MapPost("/{id:long}/close", DeviceAssignmentHandlers.CloseAsync)
            .RequireAuthorization(AuthRoles.InspectionWrite)
            .Produces<DeviceAssignmentResponse>(200)
            .ProducesProblem(404)
            .ProducesProblem(409);
    }
}
