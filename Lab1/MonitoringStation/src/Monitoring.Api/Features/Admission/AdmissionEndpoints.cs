using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Admission;

public static class AdmissionEndpoints
{
    public static void MapAdmissionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admission").WithTags("Admission");

        group.MapPost("/", AdmissionWriteHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.ReadinessWrite);

        group.MapGet("/stations/{stationId:long}/current", AdmissionWriteHandlers.CurrentAsync);

        group.MapGet("/", AdmissionHandlers.GetAllAsync)
            .Produces<List<AdmissionResponse>>(200);

        group.MapGet("/{id:long}", AdmissionHandlers.GetByIdAsync)
            .Produces<AdmissionResponse>(200)
            .ProducesProblem(404);

    }
}
