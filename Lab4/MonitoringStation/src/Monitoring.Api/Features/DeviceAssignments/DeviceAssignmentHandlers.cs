using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.DeviceAssignments;

public static class DeviceAssignmentHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Assignments
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(DeviceAssignmentMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Assignments
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(DeviceAssignmentMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "DeviceAssignment not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> CreateAsync(CreateDeviceAssignment? input, MonitoringDbContext db)
    {
        var errors = DeviceAssignmentValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var request = input!;
        await using var transaction = await db.Database.BeginTransactionAsync();

        var station = await db.Stations.FindAsync(request.StationId);
        var device = await db.Devices.FindAsync(request.DeviceId);

        if (station is null || device is null)
        {
            return Results.Problem(statusCode: 404, title: "Station or device not found");
        }

        if (station.RetiredAtUtc.HasValue || device.RetiredAtUtc.HasValue)
        {
            return Results.Problem(statusCode: 409, title: "Station or device is retired");
        }

        var assignment = new DeviceAssignment
        {
            StationId = request.StationId,
            DeviceId = request.DeviceId,
            StartedAtUtc = DateTime.UtcNow
        };

        db.Assignments.Add(assignment);

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Results.Problem(statusCode: 409, title: "Assignment overlaps existing history");
        }

        return Results.Created($"/api/device-assignments/{assignment.Id}", assignment.ToResponse());
    }
    public static async Task<IResult> CloseAsync(long id, MonitoringDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var assignment = await db.Assignments.FindAsync(id);

        if (assignment is null)
        {
            return Results.Problem(statusCode: 404, title: "Assignment not found");
        }

        if (assignment.EndedAtUtc.HasValue)
        {
            return Results.Problem(statusCode: 409, title: "Assignment is already closed");
        }

        var endedAtUtc = DateTime.UtcNow;

        if (endedAtUtc <= assignment.StartedAtUtc)
        {
            return Results.Problem(statusCode: 409, title: "Closing time must follow starting time");
        }

        assignment.EndedAtUtc = endedAtUtc;

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Results.Problem(statusCode: 409, title: "Closing time conflicts with stored history");
        }

        return Results.Ok(assignment.ToResponse());
    }
}
