using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Tests;

public class AuthenticationVersionMigrationTests
{
    [Fact]
    public void Upgrade_preserves_existing_user_and_initializes_authentication_version()
    {
        using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        connection.Open();

        var options = new DbContextOptionsBuilder<MonitoringDbContext>()
            .UseSqlite(connection)
            .Options;

        using var db = new MonitoringDbContext(options);
        db.GetService<IMigrator>().Migrate("20261227200000_TelemetryProvenance");

        db.Database.ExecuteSqlRaw(
            "INSERT INTO Users(Id, Login, PasswordHash, Role, Active, CreatedAtUtc) " +
            "VALUES(7, 'legacy', 'synthetic-hash', 'Administrator', 1, '2026-12-20 12:00:00')"
        );

        db.Database.Migrate();

        var user = db.Users.Single();
        Assert.Equal(7L, user.Id);
        Assert.Equal("legacy", user.Login);
        Assert.Equal("synthetic-hash", user.PasswordHash);
        Assert.Equal("Administrator", user.Role);
        Assert.True(user.Active);
        Assert.Equal(1L, user.AuthenticationVersion);
        Assert.False(db.Database.HasPendingModelChanges());

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' " +
            "AND name='Telemetry_Immutable_UPDATE'";
        Assert.Equal(1L, command.ExecuteScalar());
    }
}
