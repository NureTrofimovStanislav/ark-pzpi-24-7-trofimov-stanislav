using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Audit;

public static class AuditEndpoints
{
    public static void MapAuditEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/audit").WithTags("Audit")
            .RequireAuthorization(AuthRoles.Administrator);

        group.MapGet("/", AuditHandlers.GetAllAsync)
            .Produces<List<AuditResponse>>(200);

        group.MapGet("/{id:long}", AuditHandlers.GetByIdAsync)
            .Produces<AuditResponse>(200)
            .ProducesProblem(404);

    }
}
