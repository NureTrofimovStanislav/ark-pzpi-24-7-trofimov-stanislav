using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Migrations;

[DbContext(typeof(MonitoringDbContext))]
[Migration("20261228040000_ReadinessEvidence")]
public sealed class ReadinessEvidence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "ReadinessEvidenceVersion", table: "Stations", type: "INTEGER", nullable: false, defaultValue: 1L);
        migrationBuilder.AddColumn<long>(
            name: "ReadinessEvidenceVersion", table: "Assessments", type: "INTEGER", nullable: false, defaultValue: 0L);

        migrationBuilder.Sql("""
            CREATE TABLE "__new_AssessmentReasons" (
                "AssessmentId" INTEGER NOT NULL,
                "ReasonCode" TEXT NOT NULL,
                "ReasonOrdinal" INTEGER NOT NULL,
                "Details" TEXT NULL,
                CONSTRAINT "PK_AssessmentReasons" PRIMARY KEY ("AssessmentId", "ReasonCode", "ReasonOrdinal"),
                CONSTRAINT "FK_AssessmentReasons_Assessments_AssessmentId" FOREIGN KEY ("AssessmentId")
                    REFERENCES "Assessments" ("Id") ON DELETE RESTRICT
            );
            INSERT INTO "__new_AssessmentReasons" ("AssessmentId", "ReasonCode", "ReasonOrdinal", "Details")
                SELECT "AssessmentId", "ReasonCode", 0, "Details" FROM "AssessmentReasons";
            DROP TABLE "AssessmentReasons";
            ALTER TABLE "__new_AssessmentReasons" RENAME TO "AssessmentReasons";
            """);

        migrationBuilder.Sql("""
            CREATE TRIGGER Evidence_Station_Retired AFTER UPDATE OF RetiredAtUtc ON Stations
            WHEN OLD.RetiredAtUtc IS NOT NEW.RetiredAtUtc
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.Id; END;
            CREATE TRIGGER Evidence_Component_Insert AFTER INSERT ON StationComponents
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            CREATE TRIGGER Evidence_Component_Update AFTER UPDATE ON StationComponents
            WHEN OLD.RequiredQuantity IS NOT NEW.RequiredQuantity OR OLD.ActualQuantity IS NOT NEW.ActualQuantity
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            CREATE TRIGGER Evidence_Component_Delete AFTER DELETE ON StationComponents
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = OLD.StationId; END;
            CREATE TRIGGER Evidence_Inspection_Insert AFTER INSERT ON Inspections
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            CREATE TRIGGER Evidence_Inspection_Update AFTER UPDATE ON Inspections
            WHEN OLD.Status IS NOT NEW.Status OR OLD.InspectedAtUtc IS NOT NEW.InspectedAtUtc
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            CREATE TRIGGER Evidence_Check_Insert AFTER INSERT ON InspectionChecks
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1
                WHERE Id = (SELECT StationId FROM Inspections WHERE Id = NEW.InspectionId); END;
            CREATE TRIGGER Evidence_Check_Update AFTER UPDATE ON InspectionChecks
            WHEN OLD.Result IS NOT NEW.Result OR OLD.CheckType IS NOT NEW.CheckType
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1
                WHERE Id = (SELECT StationId FROM Inspections WHERE Id = NEW.InspectionId); END;
            CREATE TRIGGER Evidence_Check_Delete AFTER DELETE ON InspectionChecks
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1
                WHERE Id = (SELECT StationId FROM Inspections WHERE Id = OLD.InspectionId); END;
            CREATE TRIGGER Evidence_Defect_Insert AFTER INSERT ON Defects
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            CREATE TRIGGER Evidence_Defect_Update AFTER UPDATE ON Defects
            WHEN OLD.IsBlocking IS NOT NEW.IsBlocking OR OLD.ClosedAtUtc IS NOT NEW.ClosedAtUtc
            BEGIN UPDATE Stations SET ReadinessEvidenceVersion = ReadinessEvidenceVersion + 1 WHERE Id = NEW.StationId; END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Evidence history cannot be downgraded without losing reasons.");
    }
}
