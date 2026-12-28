using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Readiness;

public static class ReadinessEndpoints
{
    public static void MapReadinessEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/readiness").WithTags("Readiness");

        group.MapPost("/stations/{stationId:long}", ReadinessCreationHandler.CreateAsync)
            .RequireAuthorization(AuthRoles.ReadinessWrite);

        group.MapGet("/", ReadinessHandlers.GetAllAsync)
            .Produces<List<ReadinessResponse>>(200);

        group.MapGet("/{id:long}", ReadinessHandlers.GetByIdAsync)
            .Produces<ReadinessResponse>(200)
            .ProducesProblem(404);

        group.MapGet("/{id:long}/reasons", ReadinessHandlers.GetReasonsAsync)
            .Produces<List<AssessmentReasonResponse>>(200)
            .ProducesProblem(404);

        group.MapGet("/{id:long}/components", ReadinessHandlers.GetComponentsAsync)
            .Produces<List<AssessmentComponentResponse>>(200)
            .ProducesProblem(404);

        group.MapGet("/{id:long}/telemetry", ReadinessHandlers.GetTelemetryAsync)
            .Produces<List<AssessmentTelemetryResponse>>(200)
            .ProducesProblem(404)
            .ProducesProblem(409);

        group.MapGet("/{id:long}/defects", ReadinessHandlers.GetDefectsAsync)
            .Produces<List<AssessmentDefectResponse>>(200)
            .ProducesProblem(404)
            .ProducesProblem(409);

    }
}
