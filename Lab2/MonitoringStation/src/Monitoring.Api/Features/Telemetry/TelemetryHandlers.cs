using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Telemetry;

public static class TelemetryHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Telemetry
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(TelemetryMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Telemetry
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(TelemetryMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Telemetry not found");
        }

        return Results.Ok(item);
    }

}
