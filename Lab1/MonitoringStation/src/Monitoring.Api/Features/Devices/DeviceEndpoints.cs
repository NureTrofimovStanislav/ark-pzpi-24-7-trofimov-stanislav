using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Devices;

public static class DeviceEndpoints
{
    public static void MapDeviceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/devices").WithTags("Devices");

        group.MapGet("/", DeviceHandlers.GetAllAsync)
            .Produces<List<DeviceResponse>>(200);

        group.MapGet("/{id:long}", DeviceHandlers.GetByIdAsync)
            .Produces<DeviceResponse>(200)
            .ProducesProblem(404);

        group.MapPost("/", DeviceHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.Administrator)
            .Produces<DeviceResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(409);

    }
}
