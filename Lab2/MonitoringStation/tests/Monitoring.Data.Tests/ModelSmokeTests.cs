using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Monitoring.Data.Tests;

public class ModelSmokeTests
{
    [Fact]
    public void Model_can_create_schema_in_sqlite_memory()
    {
        using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        connection.Open();
        using var db = new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(connection).Options);
        Assert.True(db.Database.EnsureCreated());
        Assert.Contains(db.Model.GetEntityTypes(), e => e.ClrType == typeof(Telemetry));
    }
}
