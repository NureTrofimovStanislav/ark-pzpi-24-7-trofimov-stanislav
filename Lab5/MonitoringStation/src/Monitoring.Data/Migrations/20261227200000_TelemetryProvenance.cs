using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Migrations;

[DbContext(typeof(MonitoringDbContext))]
[Migration("20261227200000_TelemetryProvenance")]
public sealed class TelemetryProvenance : Migration
{
    private static string Valid(string col) => $"typeof({col})='text' AND length({col})=27 AND {col} GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9] [0-9][0-9]:[0-9][0-9]:[0-9][0-9].[0-9][0-9][0-9][0-9][0-9][0-9][0-9]' AND strftime('%Y-%m-%d %H:%M:%S',substr({col},1,19),'+0 seconds') IS substr({col},1,19) AND substr({col},1,4)<>'0000'";
    private static string Invalid(string p) => $"NOT ({Valid(p+"ObservedAtUtc")}) OR NOT ({Valid(p+"ReceivedAtUtc")}) OR NOT EXISTS (SELECT 1 FROM Assignments a WHERE a.Id={p}AssignmentId AND a.DeviceId={p}DeviceId AND {p}ObservedAtUtc>=a.StartedAtUtc AND (a.EndedAtUtc IS NULL OR {p}ObservedAtUtc<a.EndedAtUtc)) OR NOT EXISTS (SELECT 1 FROM DeviceProfiles d WHERE d.Id={p}ProfileId AND d.DeviceId={p}DeviceId)";
    protected override void Up(MigrationBuilder m)
    {
        m.Sql("CREATE TEMP TABLE telemetry_guard(ok INTEGER NOT NULL CHECK(ok=1));");
        m.Sql($"INSERT INTO telemetry_guard SELECT 0 FROM Telemetry t WHERE {Invalid("t.")} LIMIT 1;");
        m.Sql("DROP TABLE telemetry_guard;");
        m.Sql($"CREATE TRIGGER Telemetry_Validate_INSERT BEFORE INSERT ON Telemetry BEGIN SELECT CASE WHEN {Invalid("NEW.")} THEN RAISE(ABORT,'invalid telemetry provenance or time') END; END;");
        m.Sql("CREATE TRIGGER Telemetry_Immutable_UPDATE BEFORE UPDATE ON Telemetry BEGIN SELECT RAISE(ABORT,'telemetry is immutable'); END;");
        m.Sql("CREATE TRIGGER Telemetry_Immutable_DELETE BEFORE DELETE ON Telemetry BEGIN SELECT RAISE(ABORT,'telemetry is immutable'); END;");
        m.Sql("CREATE TRIGGER Telemetry_NoReplace BEFORE INSERT ON Telemetry WHEN EXISTS(SELECT 1 FROM Telemetry WHERE Id=NEW.Id OR (DeviceId=NEW.DeviceId AND EventId=NEW.EventId)) BEGIN SELECT RAISE(ABORT,'duplicate telemetry'); END;");
        m.Sql("CREATE TRIGGER Assignment_NoReplace BEFORE INSERT ON Assignments WHEN EXISTS(SELECT 1 FROM Telemetry WHERE AssignmentId=NEW.Id) BEGIN SELECT RAISE(ABORT,'assignment has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Profile_NoReplace BEFORE INSERT ON DeviceProfiles WHEN EXISTS(SELECT 1 FROM DeviceProfiles p JOIN Telemetry t ON t.ProfileId=p.Id WHERE p.Id=NEW.Id OR (p.DeviceId=NEW.DeviceId AND p.Version=NEW.Version)) BEGIN SELECT RAISE(ABORT,'profile has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Device_History_DELETE BEFORE DELETE ON Devices WHEN EXISTS(SELECT 1 FROM Telemetry WHERE DeviceId=OLD.Id) BEGIN SELECT RAISE(ABORT,'device has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Device_History_UPDATE BEFORE UPDATE OF Id ON Devices WHEN NEW.Id IS NOT OLD.Id AND EXISTS(SELECT 1 FROM Telemetry WHERE DeviceId=OLD.Id) BEGIN SELECT RAISE(ABORT,'device has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Device_History_INSERT BEFORE INSERT ON Devices WHEN EXISTS(SELECT 1 FROM Devices d JOIN Telemetry t ON t.DeviceId=d.Id WHERE d.Id=NEW.Id OR d.Code=NEW.Code) BEGIN SELECT RAISE(ABORT,'device has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Station_History_DELETE BEFORE DELETE ON Stations WHEN EXISTS(SELECT 1 FROM Assignments a JOIN Telemetry t ON t.AssignmentId=a.Id WHERE a.StationId=OLD.Id) BEGIN SELECT RAISE(ABORT,'station has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Station_History_UPDATE BEFORE UPDATE OF Id ON Stations WHEN NEW.Id IS NOT OLD.Id AND EXISTS(SELECT 1 FROM Assignments a JOIN Telemetry t ON t.AssignmentId=a.Id WHERE a.StationId=OLD.Id) BEGIN SELECT RAISE(ABORT,'station has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Station_History_INSERT BEFORE INSERT ON Stations WHEN EXISTS(SELECT 1 FROM Stations s JOIN Assignments a ON a.StationId=s.Id JOIN Telemetry t ON t.AssignmentId=a.Id WHERE s.Id=NEW.Id OR s.Code=NEW.Code) BEGIN SELECT RAISE(ABORT,'station has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Assignment_Provenance_UPDATE BEFORE UPDATE ON Assignments WHEN EXISTS(SELECT 1 FROM Telemetry t WHERE t.AssignmentId=OLD.Id) BEGIN SELECT CASE WHEN NEW.Id IS NOT OLD.Id OR NEW.StationId IS NOT OLD.StationId OR NEW.DeviceId IS NOT OLD.DeviceId OR NEW.StartedAtUtc IS NOT OLD.StartedAtUtc OR EXISTS(SELECT 1 FROM Telemetry t WHERE t.AssignmentId=OLD.Id AND (t.ObservedAtUtc<NEW.StartedAtUtc OR (NEW.EndedAtUtc IS NOT NULL AND t.ObservedAtUtc>=NEW.EndedAtUtc))) THEN RAISE(ABORT,'assignment has historical telemetry') END; END;");
        m.Sql("CREATE TRIGGER Assignment_Provenance_DELETE BEFORE DELETE ON Assignments WHEN EXISTS(SELECT 1 FROM Telemetry WHERE AssignmentId=OLD.Id) BEGIN SELECT RAISE(ABORT,'assignment has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Profile_Immutable_UPDATE BEFORE UPDATE ON DeviceProfiles WHEN EXISTS(SELECT 1 FROM Telemetry WHERE ProfileId=OLD.Id) BEGIN SELECT RAISE(ABORT,'profile has historical telemetry'); END;");
        m.Sql("CREATE TRIGGER Profile_Immutable_DELETE BEFORE DELETE ON DeviceProfiles WHEN EXISTS(SELECT 1 FROM Telemetry WHERE ProfileId=OLD.Id) BEGIN SELECT RAISE(ABORT,'profile has historical telemetry'); END;");
        foreach (var operation in new[] { "INSERT", "UPDATE", "DELETE" })
        {
            var test = operation switch { "INSERT" => "ProfileId=NEW.ProfileId", "DELETE" => "ProfileId=OLD.ProfileId", _ => "ProfileId=OLD.ProfileId OR ProfileId=NEW.ProfileId" };
            m.Sql($"CREATE TRIGGER Capability_Immutable_{operation} BEFORE {operation} ON DeviceCapabilities WHEN EXISTS(SELECT 1 FROM Telemetry WHERE {test}) BEGIN SELECT RAISE(ABORT,'profile has historical telemetry'); END;");
        }
    }
    protected override void Down(MigrationBuilder m)
    {
        foreach (var name in new[] { "Telemetry_Validate_INSERT", "Telemetry_Immutable_UPDATE", "Telemetry_Immutable_DELETE", "Telemetry_NoReplace", "Assignment_NoReplace", "Profile_NoReplace", "Device_History_DELETE", "Device_History_UPDATE", "Device_History_INSERT", "Station_History_DELETE", "Station_History_UPDATE", "Station_History_INSERT", "Assignment_Provenance_UPDATE", "Assignment_Provenance_DELETE", "Profile_Immutable_UPDATE", "Profile_Immutable_DELETE", "Capability_Immutable_INSERT", "Capability_Immutable_UPDATE", "Capability_Immutable_DELETE" }) m.Sql($"DROP TRIGGER IF EXISTS {name};");
    }
}
