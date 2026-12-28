using System.Globalization;
using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Auth;
using Monitoring.Data;

namespace Monitoring.Api.Features.Defects;

public static class DefectClosureHandler
{
    public static async Task<IResult> CloseAsync(
        long id,
        CloseDefect? request,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        if (string.IsNullOrWhiteSpace(request?.Reason))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["reason"] = ["Closure reason is required."]
            });
        }

        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var defect = await db.Defects.FindAsync(id);
            if (defect is null)
            {
                return Results.Problem(statusCode: 404, title: "Defect not found");
            }

            if (defect.ClosedAtUtc is not null)
            {
                return Results.Problem(statusCode: 409, title: "Defect is already closed");
            }

            var actorId = AuthRoles.ActorId(principal);
            defect.ClosedAtUtc = DateTime.UtcNow;
            defect.ClosedById = actorId;
            defect.ClosureReason = request.Reason.Trim();
            db.Audit.Add(new AuditEntry
            {
                ActorId = actorId,
                Action = "DefectClosed",
                TargetType = "Defect",
                TargetId = id.ToString(CultureInfo.InvariantCulture),
                OccurredAtUtc = defect.ClosedAtUtc.Value,
                Details = defect.ClosureReason
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Ok(defect.ToResponse());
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
