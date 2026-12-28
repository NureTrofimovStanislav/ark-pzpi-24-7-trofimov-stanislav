using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Readiness;
using Monitoring.Data;

namespace Monitoring.DemoSeeder;

public static class DemoGenerator
{
    public static string ValidatePath(string root, string requested)
    {
        var projectRoot = Path.GetFullPath(root);
        var demoRoot = Path.Combine(projectRoot, "demo-data");
        var target = Path.GetFullPath(requested, projectRoot);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!string.Equals(Path.GetDirectoryName(target), demoRoot, comparison) ||
            !string.Equals(Path.GetExtension(target), ".db", comparison))
        {
            throw new InvalidOperationException("The target must be a .db file directly inside demo-data.");
        }

        for (var directory = new DirectoryInfo(demoRoot); directory is not null; directory = directory.Parent)
        {
            if (directory.Exists && directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new InvalidOperationException("Symbolic links in the database path are not permitted.");
            }
        }

        if (File.Exists(target) || Directory.Exists(target))
        {
            throw new IOException("The demo database already exists; no changes were made.");
        }

        return target;
    }

    public static async Task CreateAsync(string root, string requested, string? password = null)
    {
        password ??= Environment.GetEnvironmentVariable("MONITORING_DEMO_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set MONITORING_DEMO_PASSWORD before creating the database.");
        }

        var target = ValidatePath(root, requested);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        ValidatePath(root, requested);
        using (new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder
            {
                DataSource = target,
                ForeignKeys = true,
                Pooling = false
            }.ToString())
            .Options;
        await using var db = new MonitoringDbContext(options);
        await db.Database.MigrateAsync();
        var now = DateTime.UtcNow;
        var user = new AppUser { Login = "demo-admin", Role = "Administrator", Active = true, CreatedAtUtc = now };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, password);
        var type = new ComponentType { Code = "DEMO-POWER", Name = "Живлення", Active = true };
        db.AddRange(user, type);
        await db.SaveChangesAsync();

        for (var index = 0; index < 3; index++)
        {
            var station = new Station { Code = $"DEMO-{index + 1}", Name = $"Демонстраційна станція {index + 1}", CreatedAtUtc = now };
            var device = new IoTDevice { Code = $"DEMO-DEVICE-{index + 1}", Model = "Програмний пристрій", CreatedAtUtc = now };
            db.AddRange(station, device);
            await db.SaveChangesAsync();
            db.StationComponents.Add(new StationComponent
            {
                StationId = station.Id,
                ComponentTypeId = type.Id,
                RequiredQuantity = 1,
                ActualQuantity = index == 1 ? 0 : 1
            });
            var profile = new DeviceProfile { DeviceId = device.Id, Version = 1, RecordedAtUtc = now, CalibrationStatus = "Unknown" };
            var assignment = new DeviceAssignment { DeviceId = device.Id, StationId = station.Id, StartedAtUtc = now };
            db.AddRange(profile, assignment);
            await db.SaveChangesAsync();
            db.Telemetry.Add(new Telemetry
            {
                DeviceId = device.Id,
                ProfileId = profile.Id,
                AssignmentId = assignment.Id,
                EventId = $"demo-event-{index + 1}",
                ObservedAtUtc = now,
                ReceivedAtUtc = now,
                TemperatureC = index == 0 ? 25 : index == 1 ? 48 : 37,
                VoltageV = index == 1 ? 9 : 12,
                EnclosureOpen = index == 1,
                SelfTestPassed = true,
                QualityCode = "DemonstrationOnly",
                QualityNote = "Synthetic demonstration data"
            });

            if (index != 2)
            {
                var inspection = new Inspection
                {
                    StationId = station.Id,
                    InspectorId = user.Id,
                    InspectedAtUtc = now,
                    RecordedAtUtc = now,
                    Status = "Completed"
                };
                db.Inspections.Add(inspection);
                await db.SaveChangesAsync();
                db.InspectionChecks.Add(new InspectionCheck { InspectionId = inspection.Id, CheckType = "Safety", Result = "Passed" });
            }

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))], "demo"));
            var result = await ReadinessCreationHandler.CreateAsync(station.Id, principal, db);
            if (result is not IStatusCodeHttpResult { StatusCode: 201 })
            {
                throw new InvalidOperationException("Readiness assessment failed; the new database may be incomplete.");
            }
        }
    }
}
