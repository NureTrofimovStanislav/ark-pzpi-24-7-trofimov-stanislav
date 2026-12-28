using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Monitoring.Data.Tests;

public class MigrationTests
{
    [Fact]
    public void Migration_creates_isolated_file_database()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);

        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Monitoring.sln")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var folder = Path.Combine(root.FullName, "migration-check");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "schema-" + Guid.NewGuid().ToString("N") + ".db");
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString());
        connection.Open();
        using var db = new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection).Options);
        db.Database.Migrate();
        Assert.Equal(5, db.Database.GetAppliedMigrations().Count());
        Assert.Empty(db.Database.GetPendingMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys";
        Assert.Equal(1L, (long)command.ExecuteScalar()!);
        command.CommandText = "PRAGMA integrity_check";
        Assert.Equal("ok", (string)command.ExecuteScalar()!);
    }
    [Fact]
    public void Migrate_creates_schema_and_records_migration()
    {
        using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        connection.Open();
        using var db = new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection).Options);
        db.Database.Migrate();
        Assert.Equal(5, db.Database.GetAppliedMigrations().Count());
        Assert.Empty(db.Database.GetPendingMigrations());
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Telemetry'";
        Assert.Equal(1L, (long)command.ExecuteScalar()!);
        command.CommandText = "PRAGMA foreign_key_check";
        using var reader = command.ExecuteReader();
        Assert.False(reader.Read());
    }
}


