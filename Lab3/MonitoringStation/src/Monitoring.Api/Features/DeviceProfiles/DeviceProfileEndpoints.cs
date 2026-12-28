using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.DeviceProfiles;

public static class DeviceProfileEndpoints
{
    public static void MapDeviceProfileEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/device-profiles").WithTags("DeviceProfiles");

        group.MapGet("/", DeviceProfileHandlers.GetAllAsync)
            .Produces<List<DeviceProfileResponse>>(200);

        group.MapGet("/{id:long}", DeviceProfileHandlers.GetByIdAsync)
            .Produces<DeviceProfileResponse>(200)
            .ProducesProblem(404);

        group.MapPost("/", DeviceProfileHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.Administrator)
            .Produces<DeviceProfileResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);

        group.MapGet("/{id:long}/capabilities", DeviceProfileHandlers.GetCapabilitiesAsync)
            .Produces<List<DeviceCapabilityResponse>>(200)
            .ProducesProblem(404);
    }
}
