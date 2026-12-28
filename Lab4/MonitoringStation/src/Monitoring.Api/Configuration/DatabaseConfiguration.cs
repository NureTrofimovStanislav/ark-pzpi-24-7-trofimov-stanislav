using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Configuration;

public static class DatabaseConfiguration
{
    public static void ConfigureDatabase(
        this WebApplicationBuilder builder
    )
    {
        var root = Path.GetFullPath(
            Path.Combine(
                builder.Environment.ContentRootPath,
                "../.."
            )
        );

        var databasePath = builder.Configuration["DatabasePath"]
            ?? Path.Combine(root, "data", "monitoring.db");

        Directory.CreateDirectory(
            Path.GetDirectoryName(
                Path.GetFullPath(databasePath)
            )!
        );

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        }.ToString();

        builder.Services.AddDbContext<MonitoringDbContext>(
            options => options.UseSqlite(connectionString)
        );
    }

    public static async Task InitializeDatabaseAsync(
        this WebApplication app
    )
    {
        await using var scope = app.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MonitoringDbContext>();

        await db.Database.MigrateAsync();
    }
}
