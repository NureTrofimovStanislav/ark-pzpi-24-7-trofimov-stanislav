using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Stations;

public static class StationHandlers
{
    public static async Task<IResult> GetAllAsync(
        MonitoringDbContext db
    )
    {
        var stations = await db.Stations
            .AsNoTracking()
            .OrderBy(station => station.Id)
            .Select(StationMapper.Projection)
            .ToListAsync();

        return Results.Ok(stations);
    }

    public static async Task<IResult> GetByIdAsync(
        long id,
        MonitoringDbContext db
    )
    {
        var station = await db.Stations
            .AsNoTracking()
            .Where(station => station.Id == id)
            .Select(StationMapper.Projection)
            .SingleOrDefaultAsync();

        if (station is null)
        {
            return Results.Problem(
                statusCode: 404,
                title: "Station not found"
            );
        }

        return Results.Ok(station);
    }

    public static async Task<IResult> CreateAsync(
        CreateStation? input,
        MonitoringDbContext db
    )
    {
        var errors = StationValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var entity = new Station
        {
            Code = input!.Code!,
            Name = input.Name!.Trim(),
            Location = input.Location,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Stations.Add(entity);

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
            return Results.Conflict(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Status = 409,
                    Title = "Station code already exists"
                }
            );
        }

        return Results.Created(
            $"/api/stations/{entity.Id}",
            entity.ToResponse()
        );
    }
}
