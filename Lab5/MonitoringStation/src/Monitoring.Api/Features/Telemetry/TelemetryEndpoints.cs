using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Telemetry;

public static class TelemetryEndpoints
{
    public static void MapTelemetryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/telemetry").WithTags("Telemetry");

        group.MapPost("/", TelemetryWriteHandler.CreateAsync)
            .RequireAuthorization(AuthRoles.ReadinessWrite)
            .Produces<TelemetryResponse>(201)
            .Produces<TelemetryResponse>(200)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);

        group.MapGet("/", TelemetryHandlers.GetAllAsync)
            .Produces<List<TelemetryResponse>>(200);

        group.MapGet("/{id:long}", TelemetryHandlers.GetByIdAsync)
            .Produces<TelemetryResponse>(200)
            .ProducesProblem(404);

    }
}
