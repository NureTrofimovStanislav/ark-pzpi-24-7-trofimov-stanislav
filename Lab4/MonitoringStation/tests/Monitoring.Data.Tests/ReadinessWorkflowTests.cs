using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Admission;
using Monitoring.Api.Features.Auth;
using Monitoring.Api.Features.Defects;
using Monitoring.Api.Features.Inspections;
using Monitoring.Api.Features.Readiness;

namespace Monitoring.Data.Tests;

public sealed class ReadinessWorkflowTests
{
    [Theory]
    [InlineData(0, "Passed", false, "Ready")]
    [InlineData(0, "Failed", false, "NotReady")]
    [InlineData(0, "NotChecked", false, "Unknown")]
    [InlineData(8, "Failed", false, "Unknown")]
    [InlineData(7, "Passed", false, "Unknown")]
    [InlineData(8, "Passed", true, "NotReady")]
    public async Task AssessmentUsesOnlyCurrentInspectionEvidence(
        int ageDays,
        string checkResult,
        bool blockingDefect,
        string expectedOutcome
    )
    {
        await using var fixture = await Fixture.CreateAsync(ageDays, checkResult, blockingDefect);

        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);

        var assessment = await fixture.Db.Assessments.SingleAsync();
        Assert.Equal(expectedOutcome, assessment.Outcome);
        Assert.Equal(fixture.StationId, assessment.StationId);
        Assert.Single(await fixture.Db.Audit.Where(item => item.Action == "ReadinessAssessed").ToListAsync());
    }

    [Fact]
    public async Task TwoShortagesAreStoredWithTheSameReasonCode()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        fixture.Db.StationComponents.Single().ActualQuantity = 0;
        var type = new ComponentType { Code = "OTHER", Name = "Other", Active = true };
        fixture.Db.ComponentTypes.Add(type);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.StationComponents.Add(new StationComponent
        {
            StationId = fixture.StationId,
            ComponentTypeId = type.Id,
            RequiredQuantity = 1,
            ActualQuantity = 0
        });
        await fixture.Db.SaveChangesAsync();

        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);

        Assert.Equal(2, await fixture.Db.AssessmentReasons.CountAsync(item => item.ReasonCode == "COMPONENT_SHORTAGE"));
    }

    [Fact]
    public async Task RepeatedUnchangedComponentDoesNotIncreaseEvidenceVersion()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        var before = await fixture.Db.Stations.AsNoTracking().SingleAsync();
        await fixture.Db.Database.ExecuteSqlRawAsync(
            "UPDATE StationComponents SET ActualQuantity = ActualQuantity WHERE StationId = {0}", fixture.StationId);
        var after = await fixture.Db.Stations.AsNoTracking().SingleAsync();

        Assert.Equal(before.ReadinessEvidenceVersion, after.ReadinessEvidenceVersion);
    }

    [Fact]
    public async Task EmptyComponentRequirementsProduceUnknown()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        fixture.Db.StationComponents.RemoveRange(fixture.Db.StationComponents);
        await fixture.Db.SaveChangesAsync();

        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);

        Assert.Equal("Unknown", (await fixture.Db.Assessments.SingleAsync()).Outcome);
        Assert.Contains(await fixture.Db.AssessmentReasons.ToListAsync(),
            item => item.ReasonCode == "COMPONENT_REQUIREMENTS_MISSING");
    }

    [Fact]
    public async Task TelemetryAssignmentAndProfileDoNotChangeEvidenceVersionOrOutcome()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        var before = await fixture.Db.Stations.AsNoTracking().SingleAsync();
        var device = new IoTDevice { Code = "D1", Model = "M1", CreatedAtUtc = DateTime.UtcNow };
        fixture.Db.Devices.Add(device);
        await fixture.Db.SaveChangesAsync();
        var assignment = new DeviceAssignment
        {
            StationId = fixture.StationId,
            DeviceId = device.Id,
            StartedAtUtc = DateTime.UtcNow.AddMinutes(-10)
        };
        var profile = new DeviceProfile
        {
            DeviceId = device.Id,
            Version = 1,
            RecordedAtUtc = DateTime.UtcNow.AddMinutes(-10),
            CalibrationStatus = "Unknown"
        };
        fixture.Db.AddRange(assignment, profile);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.Telemetry.Add(new Telemetry
        {
            AssignmentId = assignment.Id,
            DeviceId = device.Id,
            ProfileId = profile.Id,
            EventId = "event-1",
            ObservedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            ReceivedAtUtc = DateTime.UtcNow,
            QualityCode = "DemonstrationOnly",
            SelfTestPassed = false
        });
        await fixture.Db.SaveChangesAsync();

        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);

        var after = await fixture.Db.Stations.AsNoTracking().SingleAsync();
        Assert.Equal(before.ReadinessEvidenceVersion, after.ReadinessEvidenceVersion);
        Assert.Equal("Ready", (await fixture.Db.Assessments.SingleAsync()).Outcome);
        Assert.Single(await fixture.Db.AssessmentTelemetry.ToListAsync());
    }

    [Fact]
    public async Task CompletedInspectionRejectsAdditionalChecks()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        var inspection = await fixture.Db.Inspections.SingleAsync();

        var response = await InspectionLifecycleHandlers.AddCheckAsync(
            inspection.Id,
            new InspectionCheckInput("New", "Passed", null),
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Equal(1, await fixture.Db.InspectionChecks.CountAsync());
    }

    [Fact]
    public async Task ClosedDefectIsAuditedAndCannotBeClosedTwice()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", true);
        var defect = await fixture.Db.Defects.SingleAsync();

        await DefectClosureHandler.CloseAsync(defect.Id, new CloseDefect("Repaired"), fixture.User, fixture.Db);
        var repeat = await DefectClosureHandler.CloseAsync(
            defect.Id,
            new CloseDefect("Again"),
            fixture.User,
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(repeat).StatusCode);
        Assert.Equal("Repaired", (await fixture.Db.Defects.SingleAsync()).ClosureReason);
        Assert.Single(await fixture.Db.Audit.Where(item => item.Action == "DefectClosed").ToListAsync());
    }

    [Fact]
    public async Task ChangedEvidencePreventsApprovalOfOldAssessment()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);
        var assessment = await fixture.Db.Assessments.SingleAsync();
        await fixture.Db.Database.ExecuteSqlRawAsync(
            "UPDATE StationComponents SET ActualQuantity = 0 WHERE StationId = {0}", fixture.StationId);

        var response = await AdmissionWriteHandlers.CreateAsync(
            new CreateAdmission(fixture.StationId, assessment.Id, "Approved", "Ready"),
            fixture.User,
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Decisions.ToListAsync());
    }

    [Fact]
    public async Task RejectingAnAssessmentIsAudited()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Failed", false);
        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);
        var assessment = await fixture.Db.Assessments.SingleAsync();

        var result = await AdmissionWriteHandlers.CreateAsync(
            new CreateAdmission(fixture.StationId, assessment.Id, "Rejected", "Unsafe"),
            fixture.User,
            fixture.Db
        );

        Assert.Equal(201, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal("Rejected", (await fixture.Db.Decisions.SingleAsync()).Decision);
        Assert.Single(await fixture.Db.Audit.Where(item => item.Action == "AdmissionDecided").ToListAsync());
    }

    [Fact]
    public async Task LaterRejectionReplacesThePriorApproval()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);
        var assessment = await fixture.Db.Assessments.SingleAsync();
        await AdmissionWriteHandlers.CreateAsync(
            new CreateAdmission(fixture.StationId, assessment.Id, "Approved", "Ready"),
            fixture.User,
            fixture.Db
        );
        await AdmissionWriteHandlers.CreateAsync(
            new CreateAdmission(fixture.StationId, assessment.Id, "Rejected", "Withdrawn"),
            fixture.User,
            fixture.Db
        );

        var result = await AdmissionWriteHandlers.CurrentAsync(fixture.StationId, fixture.Db);

        var json = System.Text.Json.JsonSerializer.Serialize(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value
        );
        Assert.Contains("\"IsCurrent\":false", json);
    }

    [Fact]
    public async Task AuditFailureRollsBackAssessmentAndItsEvidence()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        await fixture.Db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER RejectAudit BEFORE INSERT ON Audit BEGIN SELECT RAISE(ABORT, 'audit failure'); END"
        );

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db));
        fixture.Db.ChangeTracker.Clear();

        Assert.Empty(await fixture.Db.Assessments.ToListAsync());
        Assert.Empty(await fixture.Db.AssessmentComponents.ToListAsync());
        Assert.Empty(await fixture.Db.AssessmentReasons.ToListAsync());
    }

    [Fact]
    public async Task ConcurrentApprovalAndBlockingDefectCannotLeaveCurrentApproval()
    {
        await using var fixture = await Fixture.CreateAsync(0, "Passed", false);
        await ReadinessCreationHandler.CreateAsync(fixture.StationId, fixture.User, fixture.Db);
        var assessment = await fixture.Db.Assessments.SingleAsync();
        await using var approvalDb = fixture.NewContext();
        await using var defectDb = fixture.NewContext();
        using var start = new ManualResetEventSlim();

        var approvalTask = Task.Run(async () =>
        {
            start.Wait();
            return await AdmissionWriteHandlers.CreateAsync(
                new CreateAdmission(fixture.StationId, assessment.Id, "Approved", "Ready"),
                fixture.User,
                approvalDb
            );
        });
        var defectTask = Task.Run(async () =>
        {
            start.Wait();
            return await DefectHandlers.CreateAsync(
                new CreateDefect(fixture.StationId, null, null, "Blocking", true, 1),
                fixture.User,
                defectDb
            );
        });
        start.Set();
        await Task.WhenAll(approvalTask, defectTask);

        fixture.Db.ChangeTracker.Clear();
        Assert.Single(await fixture.Db.Defects.Where(item => item.IsBlocking && item.ClosedAtUtc == null).ToListAsync());
        var current = await AdmissionWriteHandlers.CurrentAsync(fixture.StationId, fixture.Db);
        var json = System.Text.Json.JsonSerializer.Serialize(Assert.IsAssignableFrom<IValueHttpResult>(current).Value);
        Assert.Contains("\"IsCurrent\":false", json);
    }

    private sealed class Fixture(SqliteConnection connection, MonitoringDbContext db, long stationId, ClaimsPrincipal user)
        : IAsyncDisposable
    {
        public MonitoringDbContext Db { get; } = db;
        public long StationId { get; } = stationId;
        public ClaimsPrincipal User { get; } = user;

        public static async Task<Fixture> CreateAsync(int ageDays, string checkResult, bool blockingDefect)
        {
            var connection = new SqliteConnection(
                $"Data Source=lab3-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True;Default Timeout=3"
            );
            await connection.OpenAsync();
            var db = new MonitoringDbContext(
                new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection).Options
            );
            await db.Database.MigrateAsync();
            var station = new Station { Code = "S1", Name = "Station", CreatedAtUtc = DateTime.UtcNow };
            var user = new AppUser
            {
                Login = "inspector",
                PasswordHash = "hash",
                Role = AuthRoles.Administrator,
                Active = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            var type = new ComponentType { Code = "TYPE", Name = "Type", Active = true };
            db.AddRange(station, user, type);
            await db.SaveChangesAsync();
            db.StationComponents.Add(new StationComponent
            {
                StationId = station.Id,
                ComponentTypeId = type.Id,
                RequiredQuantity = 1,
                ActualQuantity = 1
            });
            var inspection = new Inspection
            {
                StationId = station.Id,
                InspectorId = user.Id,
                Status = "Completed",
                InspectedAtUtc = DateTime.UtcNow.AddDays(-ageDays).AddMinutes(-1),
                RecordedAtUtc = DateTime.UtcNow
            };
            db.Inspections.Add(inspection);
            await db.SaveChangesAsync();
            db.InspectionChecks.Add(new InspectionCheck
            {
                InspectionId = inspection.Id,
                CheckType = "Safety",
                Result = checkResult
            });
            if (blockingDefect)
            {
                db.Defects.Add(new Defect
                {
                    StationId = station.Id,
                    Description = "Defect",
                    IsBlocking = true,
                    ReportedAtUtc = DateTime.UtcNow,
                    ReportedById = user.Id
                });
            }

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture))],
                "test"
            ));
            return new Fixture(connection, db, station.Id, principal);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await connection.DisposeAsync();
        }

        public MonitoringDbContext NewContext()
        {
            return new MonitoringDbContext(
                new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection.ConnectionString).Options
            );
        }
    }
}
