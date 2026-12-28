using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Inspections;

public static class InspectionLifecycleHandlers
{
    public static async Task<IResult> AddCheckAsync(long id, InspectionCheckInput? input, MonitoringDbContext db)
    {
        if (string.IsNullOrWhiteSpace(input?.CheckType) ||
            input.Result?.Trim() is not ("Passed" or "Failed" or "NotChecked"))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["check"] = ["A check type and valid result are required."]
            });
        }

        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var inspection = await db.Inspections.FindAsync(id);

            if (inspection is null)
            {
                return Results.Problem(statusCode: 404, title: "Inspection not found");
            }

            if (inspection.Status != "InProgress")
            {
                return Results.Problem(statusCode: 409, title: "Inspection is not in progress");
            }

            var type = input.CheckType.Trim();
            if (await db.InspectionChecks.AnyAsync(check => check.InspectionId == id && check.CheckType == type))
            {
                return Results.Problem(statusCode: 409, title: "Check type already exists");
            }

            db.InspectionChecks.Add(new InspectionCheck
            {
                InspectionId = id,
                CheckType = type,
                Result = input.Result.Trim(),
                Note = input.Note
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            return Results.Problem(statusCode: 409, title: "Concurrent database change; retry request");
        }
        finally
        {
            await db.Database.UseTransactionAsync(null);
            await db.Database.CloseConnectionAsync();
        }
    }

    public static async Task<IResult> CompleteAsync(long id, MonitoringDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var inspection = await db.Inspections.FindAsync(id);
            if (inspection is null)
            {
                return Results.Problem(statusCode: 404, title: "Inspection not found");
            }

            if (inspection.Status != "InProgress")
            {
                return Results.Problem(statusCode: 409, title: "Inspection is not in progress");
            }

            inspection.Status = "Completed";
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Ok(inspection.ToResponse());
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            return Results.Problem(statusCode: 409, title: "Concurrent database change; retry request");
        }
        finally
        {
            await db.Database.UseTransactionAsync(null);
            await db.Database.CloseConnectionAsync();
        }
    }
}
