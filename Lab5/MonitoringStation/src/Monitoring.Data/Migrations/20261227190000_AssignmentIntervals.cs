using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Migrations;

[DbContext(typeof(MonitoringDbContext))]
[Migration("20261227190000_AssignmentIntervals")]
public sealed class AssignmentIntervals : Migration
{
    private const string ValidStart = "typeof(StartedAtUtc) = 'text' AND length(StartedAtUtc) = 27 AND StartedAtUtc GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9] [0-9][0-9]:[0-9][0-9]:[0-9][0-9].[0-9][0-9][0-9][0-9][0-9][0-9][0-9]' AND strftime('%Y-%m-%d %H:%M:%S', substr(StartedAtUtc,1,19), '+0 seconds') IS substr(StartedAtUtc,1,19) AND substr(StartedAtUtc,1,4) <> '0000'";
    private static string Valid(string column) => ValidStart.Replace("StartedAtUtc", column, StringComparison.Ordinal);
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        var invalid = $"NOT ({Valid("StartedAtUtc")}) OR (EndedAtUtc IS NOT NULL AND NOT ({Valid("EndedAtUtc")})) OR (EndedAtUtc IS NOT NULL AND EndedAtUtc <= StartedAtUtc)";
        migrationBuilder.Sql("CREATE TEMP TABLE assignment_migration_guard (ok INTEGER NOT NULL CHECK(ok = 1));");
        migrationBuilder.Sql($"INSERT INTO assignment_migration_guard SELECT 0 FROM Assignments WHERE {invalid} LIMIT 1;");
        migrationBuilder.Sql("INSERT INTO assignment_migration_guard SELECT 0 FROM Assignments a JOIN Assignments b ON a.DeviceId=b.DeviceId AND a.Id<b.Id WHERE (a.EndedAtUtc IS NULL OR b.StartedAtUtc<a.EndedAtUtc) AND (b.EndedAtUtc IS NULL OR a.StartedAtUtc<b.EndedAtUtc) LIMIT 1;");
        migrationBuilder.Sql("DROP TABLE assignment_migration_guard;");
        migrationBuilder.Sql("CREATE UNIQUE INDEX UX_Assignments_OneOpen ON Assignments(DeviceId) WHERE EndedAtUtc IS NULL;");
        foreach (var operation in new[] { "INSERT", "UPDATE" })
        {
            var check = invalid.Replace("StartedAtUtc", "NEW.StartedAtUtc", StringComparison.Ordinal).Replace("EndedAtUtc", "NEW.EndedAtUtc", StringComparison.Ordinal);
            var exclude = operation == "UPDATE" ? "AND oldrow.Id <> OLD.Id" : "";
            migrationBuilder.Sql($"CREATE TRIGGER Assignments_Validate_{operation} BEFORE {operation} ON Assignments BEGIN SELECT CASE WHEN {check} THEN RAISE(ABORT, 'invalid assignment timestamp') END; SELECT CASE WHEN EXISTS (SELECT 1 FROM Assignments oldrow WHERE oldrow.DeviceId=NEW.DeviceId {exclude} AND (oldrow.EndedAtUtc IS NULL OR NEW.StartedAtUtc<oldrow.EndedAtUtc) AND (NEW.EndedAtUtc IS NULL OR oldrow.StartedAtUtc<NEW.EndedAtUtc)) THEN RAISE(ABORT, 'overlapping assignment') END; END;");
        }
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS Assignments_Validate_INSERT;");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS Assignments_Validate_UPDATE;");
        migrationBuilder.Sql("DROP INDEX IF EXISTS UX_Assignments_OneOpen;");
    }
}
