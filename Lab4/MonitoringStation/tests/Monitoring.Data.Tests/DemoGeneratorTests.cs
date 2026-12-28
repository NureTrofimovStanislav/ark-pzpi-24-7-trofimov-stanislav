using Monitoring.DemoSeeder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace Monitoring.Data.Tests;

public sealed class DemoGeneratorTests
{
    [Fact]
    public async Task RejectsMissingPasswordBeforeCreatingFile()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var file = Path.Combine(root, "demo-data", "demo.db");
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoGenerator.CreateAsync(root, file, ""));
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void RejectsSymbolicLinkInDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var actual = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(actual);
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(root, "demo-data"), actual);
            Assert.Throws<InvalidOperationException>(() => DemoGenerator.ValidatePath(root, "demo-data/demo.db"));
        }
        finally
        {
            Directory.Delete(Path.Combine(root, "demo-data"));
            Directory.Delete(root);
            Directory.Delete(actual);
        }
    }

    [Fact]
    public async Task CreatesConsistentScenariosAndRefusesSecondCreation()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "demo-data", "demo.db");
        try
        {
            await DemoGenerator.CreateAsync(root, file, "test-only-password");
            await Assert.ThrowsAsync<IOException>(() => DemoGenerator.CreateAsync(root, file, "test-only-password"));
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = file,
                ForeignKeys = true,
                Pooling = false
            }.ToString();
            var options = new DbContextOptionsBuilder<MonitoringDbContext>()
                .UseSqlite(connectionString).Options;
            await using var db = new MonitoringDbContext(options);
            Assert.Equal(3, await db.Stations.CountAsync());
            Assert.Equal(3, await db.Telemetry.CountAsync());
            var outcomes = await db.Assessments.Select(item => item.Outcome).ToListAsync();
            Assert.Contains("Ready", outcomes);
            Assert.Contains("NotReady", outcomes);
            Assert.Contains("Unknown", outcomes);
            Assert.Equal(3, await db.Telemetry.Join(db.Assignments, t => t.AssignmentId, a => a.Id,
                (t, a) => new { t.DeviceId, AssignedDevice = a.DeviceId }).CountAsync(x => x.DeviceId == x.AssignedDevice));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void RejectsPathOutsideDemoDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Assert.Throws<InvalidOperationException>(() => DemoGenerator.ValidatePath(root, "../work.db"));
    }

    [Fact]
    public void RejectsExistingFileWithoutChangingIt()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, "demo-data");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "existing.db");
        File.WriteAllText(file, "preserve");
        try
        {
            Assert.Throws<IOException>(() => DemoGenerator.ValidatePath(root, file));
            Assert.Equal("preserve", File.ReadAllText(file));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
