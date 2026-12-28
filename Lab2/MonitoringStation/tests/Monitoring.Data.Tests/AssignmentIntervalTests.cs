using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Tests;

public class AssignmentIntervalTests
{
    private static void Execute(SqliteConnection c, string sql) { using var cmd = c.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
    private static SqliteConnection Create(string source = ":memory:")
    {
        var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = source, ForeignKeys = true, DefaultTimeout = 5 }.ToString()); c.Open();
        using var db = new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options); db.Database.Migrate();
        Execute(c, "INSERT INTO Stations(Id,Code,Name,CreatedAtUtc) VALUES(1,'A','A','2026-01-01'),(2,'B','B','2026-01-01'); INSERT INTO Devices(Id,Code,Model,CreatedAtUtc) VALUES(1,'X','X','2026-01-01'),(2,'Y','Y','2026-01-01');");
        return c;
    }
    private const string T0 = "2026-01-01 00:00:00.0000000";
    private const string T1 = "2026-01-02 00:00:00.0000000";
    private const string T2 = "2026-01-03 00:00:00.0000000";
    private static string Add(long id, long device, string start, string? end) => $"INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc,EndedAtUtc) VALUES({id},1,{device},'{start}',{(end is null ? "NULL" : "'" + end + "'")})";
    [Fact] public void Adjacent_reassignment_and_different_device_are_permitted()
    {
        using var c = Create(); Execute(c, Add(1,1,T0,null)); Execute(c,$"UPDATE Assignments SET EndedAtUtc='{T1}' WHERE Id=1");
        Execute(c,$"INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc) VALUES(2,2,1,'{T1}')"); Execute(c,Add(3,2,T0,null));
    }
    [Theory]
    [InlineData("2026-01-01 12:00:00.0000000","2026-01-04 00:00:00.0000000")]
    [InlineData("2025-12-31 00:00:00.0000000","2026-01-04 00:00:00.0000000")]
    [InlineData("2026-01-01 12:00:00.0000000","2026-01-01 13:00:00.0000000")]
    public void Intersections_are_rejected(string start,string end)
    {
        using var c=Create(); Execute(c,Add(1,1,T0,T2)); Assert.Throws<SqliteException>(()=>Execute(c,Add(2,1,start,end)));
        using var cmd=c.CreateCommand(); cmd.CommandText="SELECT COUNT(*) FROM Assignments"; Assert.Equal(1L,(long)cmd.ExecuteScalar()!);
    }
    [Fact] public void Open_overlap_and_conflicting_update_are_rejected()
    {
        using var c=Create(); Execute(c,Add(1,1,T0,T1)); Execute(c,Add(2,1,T1,null));
        Assert.Throws<SqliteException>(()=>Execute(c,Add(3,1,T2,null)));
        Assert.Throws<SqliteException>(()=>Execute(c,$"UPDATE Assignments SET StartedAtUtc='{T0}' WHERE Id=2"));
        using var cmd=c.CreateCommand(); cmd.CommandText="SELECT StartedAtUtc FROM Assignments WHERE Id=2"; Assert.Equal(T1,(string)cmd.ExecuteScalar()!);
    }
    [Theory]
    [InlineData("2026-01-01 00:00:00.0000000")]
    [InlineData("2025-12-31 00:00:00.0000000")]
    public void Invalid_interval_is_rejected(string end) { using var c=Create(); Assert.Throws<SqliteException>(()=>Execute(c,Add(1,1,T0,end))); }
    [Theory]
    [InlineData("2026-01-01T00:00:00Z")]
    [InlineData("2026-02-30 00:00:00.0000000")]
    [InlineData("2026-01-01 00:00:00.000000X")]
    public void Noncanonical_timestamp_rejected(string start) { using var c=Create(); Assert.Throws<SqliteException>(()=>Execute(c,Add(1,1,start,null))); }
    [Fact] public async Task Independent_file_connections_cannot_commit_overlapping_intervals()
    {
        var path=Path.Combine(Path.GetTempPath(),"monitor-assignment-"+Guid.NewGuid().ToString("N")+".db");
        try {
            using var c1=Create(path); using var c2=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,ForeignKeys=true,DefaultTimeout=5}.ToString()); c2.Open();
            using var tx=c1.BeginTransaction(); using(var cmd=c1.CreateCommand()){cmd.Transaction=tx;cmd.CommandText=Add(1,1,T0,T2);cmd.ExecuteNonQuery();}
            var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var task=Task.Run(()=>{ started.SetResult(); return Assert.Throws<SqliteException>(()=>Execute(c2,Add(2,1,T1,null))); });
            await started.Task; await Task.Delay(100); tx.Commit(); var error=await task; Assert.Equal(19,error.SqliteErrorCode);
            using var verify=c2.CreateCommand(); verify.CommandText="SELECT COUNT(*) FROM Assignments"; Assert.Equal(1L,(long)verify.ExecuteScalar()!);
        } finally { SqliteConnection.ClearAllPools(); if(File.Exists(path)) File.Delete(path); }
    }
    [Fact] public void Ef_writes_fixed_precision_and_requires_utc()
    {
        using var c=Create(); using var db=new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options);
        db.Assignments.Add(new DeviceAssignment { StationId=1, DeviceId=1, StartedAtUtc=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc) }); db.SaveChanges();
        using var cmd=c.CreateCommand(); cmd.CommandText="SELECT StartedAtUtc FROM Assignments"; Assert.Equal(T0,(string)cmd.ExecuteScalar()!);
        Assert.Throws<ArgumentException>(()=>MonitoringDbContext.FormatUtc(new DateTime(2026,1,1)));
    }
    [Fact] public void Upgrade_rejects_legacy_noncanonical_data_without_rewriting_it()
    {
        using var c=new SqliteConnection("Data Source=:memory:;Foreign Keys=True"); c.Open();
        using var db=new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options);
        db.GetService<IMigrator>().Migrate("20261227173844_InitialSchema");
        Execute(c,"INSERT INTO Stations(Id,Code,Name,CreatedAtUtc) VALUES(1,'A','A','2026-01-01'); INSERT INTO Devices(Id,Code,Model,CreatedAtUtc) VALUES(1,'X','X','2026-01-01'); INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc) VALUES(1,1,1,'2026-01-01 00:00:00');");
        Assert.Throws<SqliteException>(()=>db.Database.Migrate());
        using var cmd=c.CreateCommand(); cmd.CommandText="SELECT StartedAtUtc FROM Assignments WHERE Id=1"; Assert.Equal("2026-01-01 00:00:00",(string)cmd.ExecuteScalar()!);
        Assert.Single(db.Database.GetAppliedMigrations());
    }
}
