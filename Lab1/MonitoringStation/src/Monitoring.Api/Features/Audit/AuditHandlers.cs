using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Audit;

public static class AuditHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Audit
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(AuditMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Audit
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(AuditMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Audit not found");
        }

        return Results.Ok(item);
    }

}
