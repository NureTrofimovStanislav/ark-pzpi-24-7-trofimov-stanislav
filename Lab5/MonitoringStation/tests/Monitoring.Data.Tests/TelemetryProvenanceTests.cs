using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Tests;

public class TelemetryProvenanceTests
{
    private const string T0="2026-01-01 00:00:00.0000000", T1="2026-01-02 00:00:00.0000000", T2="2026-01-03 00:00:00.0000000";
    private static void Run(SqliteConnection c,string s) { using var cmd=c.CreateCommand(); cmd.CommandText=s; cmd.ExecuteNonQuery(); }
    private static SqliteConnection Setup()
    {
        var c=new SqliteConnection("Data Source=:memory:;Foreign Keys=True"); c.Open();
        using(var db=new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options)) db.Database.Migrate();
        Run(c,$"INSERT INTO Stations(Id,Code,Name,CreatedAtUtc) VALUES(1,'A','A','2026-01-01'),(2,'B','B','2026-01-01'); INSERT INTO Devices(Id,Code,Model,CreatedAtUtc) VALUES(1,'X','X','2026-01-01'),(2,'Y','Y','2026-01-01'); INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc,EndedAtUtc) VALUES(1,1,1,'{T0}','{T1}'),(2,2,1,'{T1}',NULL),(3,1,2,'{T0}',NULL); INSERT INTO DeviceProfiles(Id,DeviceId,Version,RecordedAtUtc,CalibrationStatus) VALUES(1,1,1,'{T0}','unknown'),(2,2,1,'{T0}','unknown'); INSERT INTO DeviceCapabilities(ProfileId,MeasurementKind,Unit,DeclaredAccuracy,DemonstrationOnly) VALUES(1,'temperature','C',1,1);");
        return c;
    }
    private static string Insert(int id,int assignment,int device,int profile,string observed,string received,string evt) => $"INSERT INTO Telemetry(Id,AssignmentId,DeviceId,ProfileId,EventId,ObservedAtUtc,ReceivedAtUtc,QualityCode) VALUES({id},{assignment},{device},{profile},'{evt}','{observed}','{received}','valid')";
    private static void Seed(SqliteConnection c)=>Run(c,Insert(1,1,1,1,T0,T2,"event1"));
    [Fact] public void Delayed_event_retains_old_station_after_reassignment()
    {
        using var c=Setup(); Seed(c); using var cmd=c.CreateCommand(); cmd.CommandText="SELECT a.StationId FROM Telemetry t JOIN Assignments a ON a.Id=t.AssignmentId WHERE t.Id=1"; Assert.Equal(1L,(long)cmd.ExecuteScalar()!);
    }
    [Theory]
    [InlineData(3,1,1)] [InlineData(1,1,2)]
    public void Mismatched_assignment_or_profile_rejected(int assignment,int device,int profile) { using var c=Setup(); Assert.Throws<SqliteException>(()=>Run(c,Insert(1,assignment,device,profile,T0,T1,"bad"))); }
    [Fact] public void Half_open_boundaries_and_late_delivery()
    {
        using var c=Setup(); Seed(c); Assert.Throws<SqliteException>(()=>Run(c,Insert(2,1,1,1,T1,T2,"end"))); Assert.Throws<SqliteException>(()=>Run(c,Insert(3,1,1,1,"2025-12-31 23:59:59.9999999",T2,"before"))); Run(c,Insert(4,2,1,1,T1,T2,"new"));
    }
    [Theory]
    [InlineData("UPDATE Telemetry SET AssignmentId=2 WHERE Id=1")]
    [InlineData("DELETE FROM Telemetry WHERE Id=1")]
    [InlineData("UPDATE Assignments SET StationId=2 WHERE Id=1")]
    [InlineData("UPDATE Assignments SET StartedAtUtc='2025-12-31 00:00:00.0000000' WHERE Id=1")]
    [InlineData("UPDATE Assignments SET EndedAtUtc='2026-01-01 00:00:00.0000000' WHERE Id=1")]
    [InlineData("DELETE FROM Assignments WHERE Id=1")]
    [InlineData("UPDATE DeviceProfiles SET CalibrationStatus='changed' WHERE Id=1")]
    [InlineData("DELETE FROM DeviceProfiles WHERE Id=1")]
    [InlineData("UPDATE DeviceCapabilities SET DeclaredAccuracy=2 WHERE ProfileId=1")]
    [InlineData("DELETE FROM DeviceCapabilities WHERE ProfileId=1")]
    [InlineData("INSERT INTO DeviceCapabilities(ProfileId,MeasurementKind,Unit,DemonstrationOnly) VALUES(1,'voltage','V',1)")]
    [InlineData("INSERT OR REPLACE INTO DeviceProfiles(Id,DeviceId,Version,RecordedAtUtc,CalibrationStatus) VALUES(1,1,1,'2026-01-01','changed')")]
    public void Historical_context_cannot_be_changed(string sql) { using var c=Setup(); Seed(c); Assert.Throws<SqliteException>(()=>Run(c,sql)); }
    [Fact] public void Duplicate_rejected_even_after_reassignment() { using var c=Setup(); Seed(c); Assert.Throws<SqliteException>(()=>Run(c,Insert(2,2,1,1,T1,T2,"event1"))); }
    [Fact] public void New_profile_does_not_modify_old_capability() { using var c=Setup(); Seed(c); Run(c,$"INSERT INTO DeviceProfiles(Id,DeviceId,Version,RecordedAtUtc,CalibrationStatus) VALUES(3,1,2,'{T2}','unknown'); INSERT INTO DeviceCapabilities(ProfileId,MeasurementKind,Unit,DeclaredAccuracy,DemonstrationOnly) VALUES(3,'temperature','C',2,1)"); using var cmd=c.CreateCommand(); cmd.CommandText="SELECT DeclaredAccuracy FROM DeviceCapabilities WHERE ProfileId=1"; Assert.Equal(1.0,(double)cmd.ExecuteScalar()!); }
    [Fact] public void Ef_datetime_conversion_and_null_values_work() { using var c=Setup(); using var db=new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options); db.Telemetry.Add(new Telemetry { AssignmentId=1,DeviceId=1,ProfileId=1,EventId="ef", ObservedAtUtc=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc),ReceivedAtUtc=new DateTime(2026,1,3,0,0,0,DateTimeKind.Utc),QualityCode="unknown" }); db.SaveChanges(); Assert.Null(db.Telemetry.Single().VoltageV); }
    [Fact] public void Upgrade_refuses_noncanonical_legacy_telemetry_without_modification()
    {
        using var c=new SqliteConnection("Data Source=:memory:;Foreign Keys=True"); c.Open();
        using var db=new MonitoringDbContext(new DbContextOptionsBuilder<MonitoringDbContext>().UseSqlite(c).Options);
        db.GetService<IMigrator>().Migrate("20261227190000_AssignmentIntervals");
        Run(c,$"INSERT INTO Stations(Id,Code,Name,CreatedAtUtc) VALUES(1,'A','A','2026-01-01'); INSERT INTO Devices(Id,Code,Model,CreatedAtUtc) VALUES(1,'X','X','2026-01-01'); INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc) VALUES(1,1,1,'{T0}'); INSERT INTO DeviceProfiles(Id,DeviceId,Version,RecordedAtUtc,CalibrationStatus) VALUES(1,1,1,'{T0}','unknown');");
        Run(c,Insert(1,1,1,1,"2026-01-01 00:00:00",T2,"legacy"));
        Assert.Throws<SqliteException>(()=>db.Database.Migrate());
        using var cmd=c.CreateCommand(); cmd.CommandText="SELECT ObservedAtUtc FROM Telemetry WHERE Id=1"; Assert.Equal("2026-01-01 00:00:00",(string)cmd.ExecuteScalar()!);
        Assert.Equal(2,db.Database.GetAppliedMigrations().Count());
    }
}
