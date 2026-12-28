using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Devices;

public static class DeviceHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Devices
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(DeviceMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Devices
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(DeviceMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Device not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> CreateAsync(CreateDevice? input, MonitoringDbContext db)
    {
        var errors = DeviceValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var device = new IoTDevice
        {
            Code = input!.Code!,
            Model = input.Model!.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Devices.Add(device);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException
            {
                SqliteErrorCode: 19,
                SqliteExtendedErrorCode: 2067
            })
        {
            return Results.Problem(statusCode: 409, title: "Device code already exists");
        }

        return Results.Created($"/api/devices/{device.Id}", device.ToResponse());
    }

}
