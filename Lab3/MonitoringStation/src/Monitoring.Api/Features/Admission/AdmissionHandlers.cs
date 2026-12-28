using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Admission;

public static class AdmissionHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Decisions
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(AdmissionMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Decisions
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(AdmissionMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Admission not found");
        }

        return Results.Ok(item);
    }

}
