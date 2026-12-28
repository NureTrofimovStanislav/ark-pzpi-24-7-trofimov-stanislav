using System.Globalization;
using System.Security.Claims;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Auth;
using Monitoring.Data;

namespace Monitoring.Api.Features.Readiness;

public static class ReadinessCreationHandler
{
    public static async Task<IResult> CreateAsync(long stationId, ClaimsPrincipal principal, MonitoringDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var station = await db.Stations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == stationId);
            if (station is null)
            {
                return Results.Problem(statusCode: 404, title: "Station not found");
            }

            var now = DateTime.UtcNow;
            var components = await db.StationComponents.AsNoTracking()
                .Where(item => item.StationId == stationId)
                .OrderBy(item => item.ComponentTypeId)
                .ToListAsync();
            var inspection = await db.Inspections.AsNoTracking()
                .Where(item => item.StationId == stationId && item.RecordedAtUtc <= now)
                .OrderByDescending(item => item.InspectedAtUtc)
                .ThenByDescending(item => item.Id)
                .FirstOrDefaultAsync();
            var checks = inspection is null
                ? []
                : await db.InspectionChecks.AsNoTracking()
                    .Where(item => item.InspectionId == inspection.Id)
                    .OrderBy(item => item.CheckType)
                    .ToListAsync();
            var defects = await db.Defects.AsNoTracking()
                .Where(item => item.StationId == stationId && item.ClosedAtUtc == null)
                .OrderBy(item => item.Id)
                .ToListAsync();
            var reasons = new List<(string Code, string Details, int Priority)>();

            if (station.RetiredAtUtc is not null)
            {
                reasons.Add(("STATION_RETIRED", "Station is retired.", 2));
            }

            if (components.Count == 0)
            {
                reasons.Add(("COMPONENT_REQUIREMENTS_MISSING", "No component requirements.", 1));
            }

            foreach (var component in components.Where(item => item.ActualQuantity < item.RequiredQuantity))
            {
                reasons.Add(("COMPONENT_SHORTAGE", $"Component {component.ComponentTypeId}: shortage " +
                    $"{(long)component.RequiredQuantity - component.ActualQuantity}.", 2));
            }

            if (inspection is null)
            {
                reasons.Add(("INSPECTION_MISSING", "No inspection is available.", 1));
            }
            else if (inspection.InspectedAtUtc > now)
            {
                reasons.Add(("INSPECTION_IN_FUTURE", "The latest inspection is in the future.", 1));
            }
            else if (now >= inspection.InspectedAtUtc.AddDays(7))
            {
                reasons.Add(("INSPECTION_EXPIRED", "The latest inspection has expired.", 1));
            }
            else if (inspection.Status != "Completed")
            {
                reasons.Add(("INSPECTION_IN_PROGRESS", "The latest inspection is not completed.", 1));
            }
            else if (checks.Count == 0)
            {
                reasons.Add(("INSPECTION_CHECKS_MISSING", "The inspection has no checks.", 1));
            }
            else
            {
                foreach (var check in checks)
                {
                    if (check.Result == "Failed")
                    {
                        reasons.Add(("INSPECTION_CHECK_FAILED", $"Check {check.CheckType} failed.", 2));
                    }
                    else if (check.Result != "Passed")
                    {
                        reasons.Add(("INSPECTION_CHECK_NOT_CHECKED", $"Check {check.CheckType} is not passed.", 1));
                    }
                }
            }

            foreach (var defect in defects)
            {
                reasons.Add(defect.IsBlocking
                    ? ("OPEN_BLOCKING_DEFECT", $"Open defect {defect.Id}.", 2)
                    : ("OPEN_NONBLOCKING_DEFECT", $"Open defect {defect.Id}.", 0));
            }

            var priority = reasons.Count == 0 ? 0 : reasons.Max(reason => reason.Priority);
            var assessment = new ReadinessAssessment
            {
                StationId = stationId,
                AssessedAtUtc = now,
                Outcome = priority == 2 ? "NotReady" : priority == 1 ? "Unknown" : "Ready",
                RuleVersion = "lab3-v1",
                InspectionId = inspection?.Id,
                ReadinessEvidenceVersion = station.ReadinessEvidenceVersion
            };
            db.Assessments.Add(assessment);
            await db.SaveChangesAsync();

            for (var index = 0; index < reasons.Count; index++)
            {
                db.AssessmentReasons.Add(new AssessmentReason
                {
                    AssessmentId = assessment.Id,
                    ReasonCode = reasons[index].Code,
                    ReasonOrdinal = index,
                    Details = reasons[index].Details
                });
            }

            db.AssessmentComponents.AddRange(components.Select(item => new AssessmentComponent
            {
                AssessmentId = assessment.Id,
                ComponentTypeId = item.ComponentTypeId,
                RequiredQuantity = item.RequiredQuantity,
                ActualQuantity = item.ActualQuantity
            }));
            db.AssessmentDefects.AddRange(defects.Select(item => new AssessmentDefect
            {
                AssessmentId = assessment.Id,
                DefectId = item.Id,
                WasBlocking = item.IsBlocking
            }));
            var telemetryIds = await (from telemetry in db.Telemetry.AsNoTracking()
                                      join assignment in db.Assignments.AsNoTracking()
                                          on telemetry.AssignmentId equals assignment.Id
                                      join profile in db.DeviceProfiles.AsNoTracking()
                                          on telemetry.ProfileId equals profile.Id
                                      where assignment.StationId == stationId &&
                                          telemetry.DeviceId == assignment.DeviceId &&
                                          telemetry.DeviceId == profile.DeviceId &&
                                          telemetry.ObservedAtUtc <= now &&
                                          telemetry.ObservedAtUtc >= assignment.StartedAtUtc &&
                                          (assignment.EndedAtUtc == null || telemetry.ObservedAtUtc < assignment.EndedAtUtc)
                                      select telemetry.Id).ToListAsync();
            db.AssessmentTelemetry.AddRange(telemetryIds.Select(id => new AssessmentTelemetry
            {
                AssessmentId = assessment.Id,
                TelemetryId = id
            }));
            db.Audit.Add(new AuditEntry
            {
                ActorId = AuthRoles.ActorId(principal),
                Action = "ReadinessAssessed",
                TargetType = "ReadinessAssessment",
                TargetId = assessment.Id.ToString(CultureInfo.InvariantCulture),
                OccurredAtUtc = now,
                Details = assessment.Outcome
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Created(
                $"/api/readiness/{assessment.Id}",
                ReadinessMapper.Projection.Compile()(assessment)
            );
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
