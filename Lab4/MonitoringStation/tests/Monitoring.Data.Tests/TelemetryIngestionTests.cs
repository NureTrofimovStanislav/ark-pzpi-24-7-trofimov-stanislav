using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Auth;
using Monitoring.Api.Features.Telemetry;

namespace Monitoring.Data.Tests;

public sealed class TelemetryIngestionTests
{
    [Fact]
    public async Task ValidEventAndIdenticalRetryCreateOneRow()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = fixture.Event();

        var first = await TelemetryWriteHandler.CreateAsync(request, fixture.Db);
        var retry = await TelemetryWriteHandler.CreateAsync(request, fixture.Db);

        Assert.Equal(201, Assert.IsAssignableFrom<IStatusCodeHttpResult>(first).StatusCode);
        Assert.Equal(200, Assert.IsAssignableFrom<IStatusCodeHttpResult>(retry).StatusCode);
        var stored = await fixture.Db.Telemetry.SingleAsync();
        Assert.Equal(request.ObservedAtUtc, stored.ObservedAtUtc);
        Assert.True(stored.ReceivedAtUtc >= stored.ObservedAtUtc);
    }

    [Fact]
    public async Task ChangedPayloadWithSameEventIdIsConflict()
    {
        await using var fixture = await Fixture.CreateAsync();
        var request = fixture.Event();
        await TelemetryWriteHandler.CreateAsync(request, fixture.Db);

        var response = await TelemetryWriteHandler.CreateAsync(request with { TemperatureC = 99 }, fixture.Db);

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Single(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task NonexistentDeviceIsNotFound()
    {
        await using var fixture = await Fixture.CreateAsync();

        var response = await TelemetryWriteHandler.CreateAsync(fixture.Event() with { DeviceId = 999 }, fixture.Db);

        Assert.Equal(404, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task InvalidMeasurementIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();

        var response = await TelemetryWriteHandler.CreateAsync(
            fixture.Event() with { TemperatureC = double.PositiveInfinity },
            fixture.Db
        );

        Assert.Equal(400, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task MeasurementBeforeAssignmentIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();

        var response = await TelemetryWriteHandler.CreateAsync(
            fixture.Event() with { ObservedAtUtc = DateTime.UtcNow.AddDays(-2) },
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task ProfileFromAnotherDeviceIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var otherDevice = new IoTDevice { Code = "other", Model = "other", CreatedAtUtc = DateTime.UtcNow.AddDays(-1) };
        fixture.Db.Devices.Add(otherDevice);
        await fixture.Db.SaveChangesAsync();
        var profile = new DeviceProfile
        {
            DeviceId = otherDevice.Id,
            Version = 1,
            RecordedAtUtc = DateTime.UtcNow.AddDays(-1),
            CalibrationStatus = "Unknown"
        };
        fixture.Db.DeviceProfiles.Add(profile);
        await fixture.Db.SaveChangesAsync();

        var response = await TelemetryWriteHandler.CreateAsync(
            fixture.Event() with { ProfileId = profile.Id },
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task EventAtAssignmentEndIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var end = DateTime.UtcNow.AddSeconds(-1);
        var assignment = await fixture.Db.Assignments.SingleAsync();
        assignment.EndedAtUtc = end;
        await fixture.Db.SaveChangesAsync();

        var response = await TelemetryWriteHandler.CreateAsync(
            fixture.Event() with { ObservedAtUtc = end },
            fixture.Db
        );

        Assert.Equal(409, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        Assert.Empty(await fixture.Db.Telemetry.ToListAsync());
    }

    [Fact]
    public async Task PostWithoutBearerTokenIsUnauthorized()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<MonitoringDbContext>(options => options.UseSqlite("Data Source=:memory:"));
        builder.Services.AddAuthentication("Bearer").AddJwtBearer();
        builder.Services.AddAuthorization(options =>
            options.AddPolicy(AuthRoles.ReadinessWrite, policy =>
                policy.RequireRole(AuthRoles.Administrator, AuthRoles.Operator)));
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapTelemetryEndpoints();
        await app.StartAsync();
        var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
        using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(addresses!.Addresses)) };

        using var response = await client.PostAsJsonAsync("/api/telemetry/", new { });

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SameEventSentConcurrentlyCreatesAtMostOneRow()
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var firstDb = fixture.NewContext();
        await using var secondDb = fixture.NewContext();
        var request = fixture.Event();
        using var start = new ManualResetEventSlim();
        var first = Task.Run(async () =>
        {
            start.Wait();
            return await TelemetryWriteHandler.CreateAsync(request, firstDb);
        });
        var second = Task.Run(async () =>
        {
            start.Wait();
            return await TelemetryWriteHandler.CreateAsync(request, secondDb);
        });

        start.Set();
        var responses = await Task.WhenAll(first, second);

        Assert.Contains(responses, item => (item as IStatusCodeHttpResult)?.StatusCode == 201);
        Assert.Single(await fixture.Db.Telemetry.ToListAsync());
    }

    private sealed class Fixture(SqliteConnection connection, MonitoringDbContext db) : IAsyncDisposable
    {
        public MonitoringDbContext Db { get; } = db;

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection(
                $"Data Source=lab4-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Foreign Keys=True;Default Timeout=3"
            );
            await connection.OpenAsync();
            var db = new MonitoringDbContext(
                new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection).Options
            );
            await db.Database.MigrateAsync();
            var station = new Station { Code = "S", Name = "Station", CreatedAtUtc = DateTime.UtcNow.AddDays(-1) };
            var device = new IoTDevice { Code = "D", Model = "Model", CreatedAtUtc = DateTime.UtcNow.AddDays(-1) };
            db.AddRange(station, device);
            await db.SaveChangesAsync();
            db.Assignments.Add(new DeviceAssignment
            {
                StationId = station.Id,
                DeviceId = device.Id,
                StartedAtUtc = DateTime.UtcNow.AddDays(-1)
            });
            db.DeviceProfiles.Add(new DeviceProfile
            {
                DeviceId = device.Id,
                Version = 1,
                RecordedAtUtc = DateTime.UtcNow.AddDays(-1),
                CalibrationStatus = "Unknown"
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            return new Fixture(connection, db);
        }

        public CreateTelemetry Event()
        {
            return new CreateTelemetry(
                1, 1, 1, Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddMinutes(-1),
                22, 12, false, true, "DemonstrationOnly", "No deviations"
            );
        }

        public MonitoringDbContext NewContext()
        {
            return new MonitoringDbContext(
                new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection.ConnectionString).Options
            );
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
