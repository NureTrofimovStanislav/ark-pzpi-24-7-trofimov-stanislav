using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Telemetry;

public static class TelemetryWriteHandler
{
    public static async Task<IResult> CreateAsync(CreateTelemetry? input, MonitoringDbContext db)
    {
        var now = DateTime.UtcNow;
        var errors = TelemetryValidator.Validate(input, now);
        if (errors.Count != 0)
        {
            return Results.ValidationProblem(errors);
        }

        var request = input!;
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            using var transaction = connection.BeginTransaction(deferred: false);
            await db.Database.UseTransactionAsync(transaction);
            var eventId = request.EventId!.Trim();
            var existing = await db.Telemetry.AsNoTracking().SingleOrDefaultAsync(
                item => item.DeviceId == request.DeviceId && item.EventId == eventId
            );

            if (existing is not null)
            {
                if (!Matches(existing, request))
                {
                    return Results.Problem(statusCode: 409, title: "Event ID already identifies different telemetry");
                }

                await transaction.CommitAsync();
                return Results.Ok(TelemetryMapper.Projection.Compile()(existing));
            }

            var deviceExists = await db.Devices.AnyAsync(item => item.Id == request.DeviceId);
            var assignment = await db.Assignments.AsNoTracking().SingleOrDefaultAsync(
                item => item.Id == request.AssignmentId
            );
            var profile = await db.DeviceProfiles.AsNoTracking().SingleOrDefaultAsync(
                item => item.Id == request.ProfileId
            );
            if (!deviceExists || assignment is null || profile is null)
            {
                return Results.Problem(statusCode: 404, title: "Device, assignment or profile not found");
            }

            var observedAt = request.ObservedAtUtc!.Value;
            if (assignment.DeviceId != request.DeviceId || profile.DeviceId != request.DeviceId ||
                observedAt < assignment.StartedAtUtc ||
                assignment.EndedAtUtc is DateTime ended && observedAt >= ended ||
                observedAt < profile.RecordedAtUtc)
            {
                return Results.Problem(statusCode: 409, title: "Telemetry provenance does not match its context");
            }

            var telemetry = new Monitoring.Data.Telemetry
            {
                AssignmentId = request.AssignmentId,
                DeviceId = request.DeviceId,
                ProfileId = request.ProfileId,
                EventId = eventId,
                ObservedAtUtc = observedAt,
                ReceivedAtUtc = now,
                TemperatureC = request.TemperatureC,
                VoltageV = request.VoltageV,
                EnclosureOpen = request.EnclosureOpen,
                SelfTestPassed = request.SelfTestPassed,
                QualityCode = request.QualityCode!.Trim(),
                QualityNote = request.QualityNote
            };
            db.Telemetry.Add(telemetry);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.Created($"/api/telemetry/{telemetry.Id}", TelemetryMapper.Projection.Compile()(telemetry));
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            return Results.Problem(statusCode: 503, title: "Database busy; retry request");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return Results.Problem(statusCode: 409, title: "Telemetry conflicts with stored history");
        }
        finally
        {
            await db.Database.UseTransactionAsync(null);
            await db.Database.CloseConnectionAsync();
        }
    }

    private static bool Matches(Monitoring.Data.Telemetry existing, CreateTelemetry input)
    {
        return existing.AssignmentId == input.AssignmentId &&
            existing.DeviceId == input.DeviceId &&
            existing.ProfileId == input.ProfileId &&
            existing.EventId == input.EventId!.Trim() &&
            existing.ObservedAtUtc == input.ObservedAtUtc &&
            existing.TemperatureC == input.TemperatureC &&
            existing.VoltageV == input.VoltageV &&
            existing.EnclosureOpen == input.EnclosureOpen &&
            existing.SelfTestPassed == input.SelfTestPassed &&
            existing.QualityCode == input.QualityCode!.Trim() &&
            existing.QualityNote == input.QualityNote;
    }
}
