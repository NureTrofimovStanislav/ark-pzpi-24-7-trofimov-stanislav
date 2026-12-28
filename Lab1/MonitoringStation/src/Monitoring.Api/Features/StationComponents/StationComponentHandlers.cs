using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.StationComponents;

public static class StationComponentHandlers
{
    public static async Task<IResult> GetAllAsync(long stationId, MonitoringDbContext db)
    {
        if (!await db.Stations.AnyAsync(station => station.Id == stationId))
        {
            return Results.Problem(statusCode: 404, title: "Station not found");
        }

        var items = await db.StationComponents
            .AsNoTracking()
            .Where(item => item.StationId == stationId)
            .OrderBy(item => item.ComponentTypeId)
            .Select(StationComponentMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetAsync(
        long stationId,
        long componentTypeId,
        MonitoringDbContext db
    )
    {
        var item = await db.StationComponents
            .AsNoTracking()
            .Where(item => item.StationId == stationId && item.ComponentTypeId == componentTypeId)
            .Select(StationComponentMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Station component not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> SetAsync(
        long stationId,
        long componentTypeId,
        SetStationComponent? input,
        MonitoringDbContext db
    )
    {
        var errors = StationComponentValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        try
        {
            await db.Database.OpenConnectionAsync();

            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);

            var station = await db.Stations.SingleOrDefaultAsync(item => item.Id == stationId);
            var componentType = await db.ComponentTypes.SingleOrDefaultAsync(item => item.Id == componentTypeId);

            if (station is null || componentType is null)
            {
                return Results.Problem(statusCode: 404, title: "Station or component type not found");
            }

            if (station.RetiredAtUtc is not null || !componentType.Active)
            {
                return Results.Problem(statusCode: 409, title: "Station retired or component type inactive");
            }

            var item = await db.StationComponents.FindAsync(stationId, componentTypeId);
            var created = item is null;

            if (created)
            {
                item = new StationComponent
                {
                    StationId = stationId,
                    ComponentTypeId = componentTypeId
                };

                db.StationComponents.Add(item);
            }

            item!.RequiredQuantity = input!.RequiredQuantity!.Value;
            item.ActualQuantity = input.ActualQuantity!.Value;

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            var response = new StationComponentResponse(
                stationId,
                componentTypeId,
                item.RequiredQuantity,
                item.ActualQuantity
            );

            if (created)
            {
                return Results.Created($"/api/stations/{stationId}/components/{componentTypeId}", response);
            }

            return Results.Ok(response);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            return Results.Problem(statusCode: 503, title: "Database busy; retry request");
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
