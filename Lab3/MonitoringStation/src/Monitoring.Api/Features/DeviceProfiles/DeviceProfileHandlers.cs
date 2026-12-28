using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.DeviceProfiles;

public static class DeviceProfileHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.DeviceProfiles
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(DeviceProfileMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.DeviceProfiles
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(DeviceProfileMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "DeviceProfile not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> CreateAsync(CreateDeviceProfile? input, MonitoringDbContext db)
    {
        var errors = DeviceProfileValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var request = input!;
        await using var transaction = await db.Database.BeginTransactionAsync();

        var device = await db.Devices.FindAsync(request.DeviceId);

        if (device is null)
        {
            return Results.Problem(statusCode: 404, title: "Device not found");
        }

        if (device.RetiredAtUtc.HasValue)
        {
            return Results.Problem(statusCode: 409, title: "Device is retired");
        }

        var profile = new DeviceProfile
        {
            DeviceId = request.DeviceId,
            Version = request.Version,
            RecordedAtUtc = DateTime.UtcNow,
            CalibrationStatus = request.CalibrationStatus!.Trim(),
            CalibrationAtUtc = request.CalibrationAtUtc,
            Notes = request.Notes
        };

        db.DeviceProfiles.Add(profile);

        try
        {
            await db.SaveChangesAsync();

            foreach (var capability in request.Capabilities!)
            {
                db.DeviceCapabilities.Add(new DeviceCapability
                {
                    ProfileId = profile.Id,
                    MeasurementKind = capability!.MeasurementKind!.Trim(),
                    SensorDescription = capability.SensorDescription,
                    Unit = capability.Unit!.Trim(),
                    RangeMin = capability.RangeMin,
                    RangeMax = capability.RangeMax,
                    DeclaredAccuracy = capability.DeclaredAccuracy,
                    AccuracyUnit = capability.AccuracyUnit,
                    AccuracyBasis = capability.AccuracyBasis,
                    DemonstrationOnly = capability.DemonstrationOnly.GetValueOrDefault()
                });
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Results.Problem(statusCode: 409, title: "Profile version or capability conflicts with stored data");
        }

        return Results.Created($"/api/device-profiles/{profile.Id}", profile.ToResponse());
    }
    public static async Task<IResult> GetCapabilitiesAsync(long id, MonitoringDbContext db)
    {
        if (!await db.DeviceProfiles.AnyAsync(profile => profile.Id == id))
        {
            return Results.Problem(statusCode: 404, title: "Profile not found");
        }

        var capabilities = await db.DeviceCapabilities
            .AsNoTracking()
            .Where(capability => capability.ProfileId == id)
            .OrderBy(capability => capability.MeasurementKind)
            .Select(DeviceCapabilityMapper.Projection)
            .ToListAsync();

        return Results.Ok(capabilities);
    }
}
