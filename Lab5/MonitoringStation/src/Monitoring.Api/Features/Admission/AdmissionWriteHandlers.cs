using System.Globalization;
using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Auth;
using Monitoring.Data;

namespace Monitoring.Api.Features.Admission;

public static class AdmissionWriteHandlers
{
    public static async Task<IResult> CreateAsync(
        CreateAdmission? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        if (input is null || input.StationId <= 0 || input.AssessmentId <= 0 ||
            input.Decision is not ("Approved" or "Rejected") || string.IsNullOrWhiteSpace(input.Reason))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["decision"] = ["Station, assessment, decision and reason are required."]
            });
        }

        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var station = await db.Stations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == input.StationId);
            var assessment = await db.Assessments.AsNoTracking().SingleOrDefaultAsync(
                item => item.Id == input.AssessmentId);
            if (station is null || assessment is null)
            {
                return Results.Problem(statusCode: 404, title: "Station or assessment not found");
            }

            if (assessment.StationId != station.Id)
            {
                return Results.Problem(statusCode: 409, title: "Assessment belongs to another station");
            }

            var now = DateTime.UtcNow;
            if (input.Decision == "Approved" &&
                (assessment.Outcome != "Ready" || !await IsCurrentAsync(station, assessment, now, db)))
            {
                return Results.Problem(statusCode: 409, title: "Assessment is not ready or is no longer current");
            }

            var decision = new AdmissionDecision
            {
                StationId = station.Id,
                AssessmentId = assessment.Id,
                DecidedById = AuthRoles.ActorId(principal),
                Decision = input.Decision,
                Reason = input.Reason.Trim(),
                DecidedAtUtc = now
            };
            db.Decisions.Add(decision);
            await db.SaveChangesAsync();
            db.Audit.Add(new AuditEntry
            {
                ActorId = decision.DecidedById,
                Action = "AdmissionDecided",
                TargetType = "AdmissionDecision",
                TargetId = decision.Id.ToString(CultureInfo.InvariantCulture),
                OccurredAtUtc = now,
                Details = decision.Decision
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Created($"/api/admission/{decision.Id}", AdmissionMapper.Projection.Compile()(decision));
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

    public static async Task<IResult> CurrentAsync(long stationId, MonitoringDbContext db)
    {
        var station = await db.Stations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == stationId);
        if (station is null)
        {
            return Results.Problem(statusCode: 404, title: "Station not found");
        }

        var decision = await db.Decisions.AsNoTracking()
            .Where(item => item.StationId == stationId)
            .OrderByDescending(item => item.DecidedAtUtc)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync();
        var assessment = decision is null ? null : await db.Assessments.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == decision.AssessmentId && item.StationId == stationId);
        var current = decision?.Decision == "Approved" && assessment is not null &&
            assessment.Outcome == "Ready" && await IsCurrentAsync(station, assessment, DateTime.UtcNow, db);
        return Results.Ok(new { StationId = stationId, DecisionId = decision?.Id, IsCurrent = current });
    }

    private static async Task<bool> IsCurrentAsync(
        Station station,
        ReadinessAssessment assessment,
        DateTime now,
        MonitoringDbContext db
    )
    {
        if (station.ReadinessEvidenceVersion != assessment.ReadinessEvidenceVersion || assessment.InspectionId is null)
        {
            return false;
        }

        var inspection = await db.Inspections.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == assessment.InspectionId && item.StationId == station.Id);
        return inspection is not null && inspection.Status == "Completed" &&
            inspection.InspectedAtUtc <= now && now < inspection.InspectedAtUtc.AddDays(7);
    }
}
