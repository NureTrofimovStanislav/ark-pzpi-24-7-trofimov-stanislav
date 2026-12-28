using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Monitoring.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ComponentTypes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Active = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentTypes", x => x.Id);
                    table.CheckConstraint("CK_ComponentType_CodeName", "length(trim(Code)) > 0 AND length(trim(Name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Devices",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", nullable: false),
                    Model = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RetiredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devices", x => x.Id);
                    table.CheckConstraint("CK_Device_CodeModel", "length(trim(Code)) > 0 AND length(trim(Model)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Stations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Location = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RetiredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stations", x => x.Id);
                    table.CheckConstraint("CK_Station_CodeName", "length(trim(Code)) > 0 AND length(trim(Name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Login = table.Column<string>(type: "TEXT", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", nullable: false),
                    Active = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.CheckConstraint("CK_User_Fields", "length(trim(Login)) > 0 AND length(trim(PasswordHash)) > 0 AND length(trim(Role)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "DeviceProfiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DeviceId = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CalibrationStatus = table.Column<string>(type: "TEXT", nullable: false),
                    CalibrationAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceProfiles", x => x.Id);
                    table.UniqueConstraint("AK_DeviceProfiles_Id_DeviceId", x => new { x.Id, x.DeviceId });
                    table.CheckConstraint("CK_Profile_Version", "Version > 0");
                    table.ForeignKey(
                        name: "FK_DeviceProfiles_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    DeviceId = table.Column<long>(type: "INTEGER", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.UniqueConstraint("AK_Assignments_Id_DeviceId", x => new { x.Id, x.DeviceId });
                    table.CheckConstraint("CK_Assignment_Interval", "EndedAtUtc IS NULL OR EndedAtUtc > StartedAtUtc");
                    table.ForeignKey(
                        name: "FK_Assignments_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StationComponents",
                columns: table => new
                {
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    ComponentTypeId = table.Column<long>(type: "INTEGER", nullable: false),
                    RequiredQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ActualQuantity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StationComponents", x => new { x.StationId, x.ComponentTypeId });
                    table.CheckConstraint("CK_StationComponent_Quantities", "RequiredQuantity >= 0 AND ActualQuantity >= 0");
                    table.ForeignKey(
                        name: "FK_StationComponents_ComponentTypes_ComponentTypeId",
                        column: x => x.ComponentTypeId,
                        principalTable: "ComponentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StationComponents_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Audit",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ActorId = table.Column<long>(type: "INTEGER", nullable: true),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    TargetType = table.Column<string>(type: "TEXT", nullable: false),
                    TargetId = table.Column<string>(type: "TEXT", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Details = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Audit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Audit_Users_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inspections",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    InspectorId = table.Column<long>(type: "INTEGER", nullable: false),
                    InspectedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inspections", x => x.Id);
                    table.UniqueConstraint("AK_Inspections_Id_StationId", x => new { x.Id, x.StationId });
                    table.ForeignKey(
                        name: "FK_Inspections_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Inspections_Users_InspectorId",
                        column: x => x.InspectorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DeviceCapabilities",
                columns: table => new
                {
                    ProfileId = table.Column<long>(type: "INTEGER", nullable: false),
                    MeasurementKind = table.Column<string>(type: "TEXT", nullable: false),
                    SensorDescription = table.Column<string>(type: "TEXT", nullable: true),
                    Unit = table.Column<string>(type: "TEXT", nullable: false),
                    RangeMin = table.Column<double>(type: "REAL", nullable: true),
                    RangeMax = table.Column<double>(type: "REAL", nullable: true),
                    DeclaredAccuracy = table.Column<double>(type: "REAL", nullable: true),
                    AccuracyUnit = table.Column<string>(type: "TEXT", nullable: true),
                    AccuracyBasis = table.Column<string>(type: "TEXT", nullable: true),
                    DemonstrationOnly = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceCapabilities", x => new { x.ProfileId, x.MeasurementKind });
                    table.CheckConstraint("CK_Capability_Range", "length(trim(MeasurementKind)) > 0 AND length(trim(Unit)) > 0 AND (RangeMin IS NULL OR RangeMax IS NULL OR RangeMin <= RangeMax) AND (DeclaredAccuracy IS NULL OR DeclaredAccuracy >= 0)");
                    table.ForeignKey(
                        name: "FK_DeviceCapabilities_DeviceProfiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "DeviceProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Telemetry",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AssignmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    DeviceId = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfileId = table.Column<long>(type: "INTEGER", nullable: false),
                    EventId = table.Column<string>(type: "TEXT", nullable: false),
                    ObservedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TemperatureC = table.Column<double>(type: "REAL", nullable: true),
                    VoltageV = table.Column<double>(type: "REAL", nullable: true),
                    EnclosureOpen = table.Column<bool>(type: "INTEGER", nullable: true),
                    SelfTestPassed = table.Column<bool>(type: "INTEGER", nullable: true),
                    QualityCode = table.Column<string>(type: "TEXT", nullable: false),
                    QualityNote = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Telemetry", x => x.Id);
                    table.CheckConstraint("CK_Telemetry_Required", "length(trim(EventId)) > 0 AND length(trim(QualityCode)) > 0");
                    table.ForeignKey(
                        name: "FK_Telemetry_Assignments_AssignmentId_DeviceId",
                        columns: x => new { x.AssignmentId, x.DeviceId },
                        principalTable: "Assignments",
                        principalColumns: new[] { "Id", "DeviceId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Telemetry_DeviceProfiles_ProfileId_DeviceId",
                        columns: x => new { x.ProfileId, x.DeviceId },
                        principalTable: "DeviceProfiles",
                        principalColumns: new[] { "Id", "DeviceId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assessments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    AssessedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Outcome = table.Column<string>(type: "TEXT", nullable: false),
                    RuleVersion = table.Column<string>(type: "TEXT", nullable: false),
                    InspectionId = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assessments", x => x.Id);
                    table.UniqueConstraint("AK_Assessments_Id_StationId", x => new { x.Id, x.StationId });
                    table.ForeignKey(
                        name: "FK_Assessments_Inspections_InspectionId_StationId",
                        columns: x => new { x.InspectionId, x.StationId },
                        principalTable: "Inspections",
                        principalColumns: new[] { "Id", "StationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assessments_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Defects",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    InspectionId = table.Column<long>(type: "INTEGER", nullable: true),
                    ComponentTypeId = table.Column<long>(type: "INTEGER", nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    IsBlocking = table.Column<bool>(type: "INTEGER", nullable: false),
                    ReportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ClosureReason = table.Column<string>(type: "TEXT", nullable: true),
                    ReportedById = table.Column<long>(type: "INTEGER", nullable: false),
                    ClosedById = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Defects", x => x.Id);
                    table.CheckConstraint("CK_Defect_Closure", "length(trim(Description)) > 0 AND ((ClosedAtUtc IS NULL AND ClosureReason IS NULL AND ClosedById IS NULL) OR (ClosedAtUtc IS NOT NULL AND ClosedAtUtc >= ReportedAtUtc AND ClosureReason IS NOT NULL AND length(trim(ClosureReason)) > 0 AND ClosedById IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_Defects_Inspections_InspectionId_StationId",
                        columns: x => new { x.InspectionId, x.StationId },
                        principalTable: "Inspections",
                        principalColumns: new[] { "Id", "StationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_StationComponents_StationId_ComponentTypeId",
                        columns: x => new { x.StationId, x.ComponentTypeId },
                        principalTable: "StationComponents",
                        principalColumns: new[] { "StationId", "ComponentTypeId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_Users_ClosedById",
                        column: x => x.ClosedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Defects_Users_ReportedById",
                        column: x => x.ReportedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InspectionChecks",
                columns: table => new
                {
                    InspectionId = table.Column<long>(type: "INTEGER", nullable: false),
                    CheckType = table.Column<string>(type: "TEXT", nullable: false),
                    Result = table.Column<string>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionChecks", x => new { x.InspectionId, x.CheckType });
                    table.ForeignKey(
                        name: "FK_InspectionChecks_Inspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "Inspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InspectionComponents",
                columns: table => new
                {
                    InspectionId = table.Column<long>(type: "INTEGER", nullable: false),
                    ComponentTypeId = table.Column<long>(type: "INTEGER", nullable: false),
                    RequiredQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ActualQuantity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionComponents", x => new { x.InspectionId, x.ComponentTypeId });
                    table.CheckConstraint("CK_InspectionComponent_Quantities", "RequiredQuantity >= 0 AND ActualQuantity >= 0");
                    table.ForeignKey(
                        name: "FK_InspectionComponents_ComponentTypes_ComponentTypeId",
                        column: x => x.ComponentTypeId,
                        principalTable: "ComponentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionComponents_Inspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "Inspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentComponents",
                columns: table => new
                {
                    AssessmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    ComponentTypeId = table.Column<long>(type: "INTEGER", nullable: false),
                    RequiredQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    ActualQuantity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentComponents", x => new { x.AssessmentId, x.ComponentTypeId });
                    table.CheckConstraint("CK_AssessmentComponent_Quantities", "RequiredQuantity >= 0 AND ActualQuantity >= 0");
                    table.ForeignKey(
                        name: "FK_AssessmentComponents_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssessmentComponents_ComponentTypes_ComponentTypeId",
                        column: x => x.ComponentTypeId,
                        principalTable: "ComponentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentReasons",
                columns: table => new
                {
                    AssessmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    ReasonCode = table.Column<string>(type: "TEXT", nullable: false),
                    Details = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentReasons", x => new { x.AssessmentId, x.ReasonCode });
                    table.ForeignKey(
                        name: "FK_AssessmentReasons_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentTelemetry",
                columns: table => new
                {
                    AssessmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    TelemetryId = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentTelemetry", x => new { x.AssessmentId, x.TelemetryId });
                    table.ForeignKey(
                        name: "FK_AssessmentTelemetry_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssessmentTelemetry_Telemetry_TelemetryId",
                        column: x => x.TelemetryId,
                        principalTable: "Telemetry",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Decisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StationId = table.Column<long>(type: "INTEGER", nullable: false),
                    AssessmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    DecidedById = table.Column<long>(type: "INTEGER", nullable: false),
                    Decision = table.Column<string>(type: "TEXT", nullable: false),
                    Reason = table.Column<string>(type: "TEXT", nullable: false),
                    DecidedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Decisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Decisions_Assessments_AssessmentId_StationId",
                        columns: x => new { x.AssessmentId, x.StationId },
                        principalTable: "Assessments",
                        principalColumns: new[] { "Id", "StationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Decisions_Stations_StationId",
                        column: x => x.StationId,
                        principalTable: "Stations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Decisions_Users_DecidedById",
                        column: x => x.DecidedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentDefects",
                columns: table => new
                {
                    AssessmentId = table.Column<long>(type: "INTEGER", nullable: false),
                    DefectId = table.Column<long>(type: "INTEGER", nullable: false),
                    WasBlocking = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentDefects", x => new { x.AssessmentId, x.DefectId });
                    table.ForeignKey(
                        name: "FK_AssessmentDefects_Assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "Assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AssessmentDefects_Defects_DefectId",
                        column: x => x.DefectId,
                        principalTable: "Defects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentComponents_ComponentTypeId",
                table: "AssessmentComponents",
                column: "ComponentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentDefects_DefectId",
                table: "AssessmentDefects",
                column: "DefectId");

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_InspectionId_StationId",
                table: "Assessments",
                columns: new[] { "InspectionId", "StationId" });

            migrationBuilder.CreateIndex(
                name: "IX_Assessments_StationId_AssessedAtUtc",
                table: "Assessments",
                columns: new[] { "StationId", "AssessedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentTelemetry_TelemetryId",
                table: "AssessmentTelemetry",
                column: "TelemetryId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_DeviceId_StartedAtUtc",
                table: "Assignments",
                columns: new[] { "DeviceId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_StationId_StartedAtUtc",
                table: "Assignments",
                columns: new[] { "StationId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Audit_ActorId",
                table: "Audit",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentTypes_Code",
                table: "ComponentTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Decisions_AssessmentId_StationId",
                table: "Decisions",
                columns: new[] { "AssessmentId", "StationId" });

            migrationBuilder.CreateIndex(
                name: "IX_Decisions_DecidedById",
                table: "Decisions",
                column: "DecidedById");

            migrationBuilder.CreateIndex(
                name: "IX_Decisions_StationId_DecidedAtUtc",
                table: "Decisions",
                columns: new[] { "StationId", "DecidedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Defects_ClosedById",
                table: "Defects",
                column: "ClosedById");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_InspectionId_StationId",
                table: "Defects",
                columns: new[] { "InspectionId", "StationId" });

            migrationBuilder.CreateIndex(
                name: "IX_Defects_ReportedById",
                table: "Defects",
                column: "ReportedById");

            migrationBuilder.CreateIndex(
                name: "IX_Defects_StationId_ClosedAtUtc",
                table: "Defects",
                columns: new[] { "StationId", "ClosedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Defects_StationId_ComponentTypeId",
                table: "Defects",
                columns: new[] { "StationId", "ComponentTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_DeviceProfiles_DeviceId_Version",
                table: "DeviceProfiles",
                columns: new[] { "DeviceId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devices_Code",
                table: "Devices",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InspectionComponents_ComponentTypeId",
                table: "InspectionComponents",
                column: "ComponentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_InspectorId",
                table: "Inspections",
                column: "InspectorId");

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_StationId_InspectedAtUtc",
                table: "Inspections",
                columns: new[] { "StationId", "InspectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StationComponents_ComponentTypeId",
                table: "StationComponents",
                column: "ComponentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Stations_Code",
                table: "Stations",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Telemetry_AssignmentId_DeviceId",
                table: "Telemetry",
                columns: new[] { "AssignmentId", "DeviceId" });

            migrationBuilder.CreateIndex(
                name: "IX_Telemetry_AssignmentId_ObservedAtUtc_Id",
                table: "Telemetry",
                columns: new[] { "AssignmentId", "ObservedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Telemetry_DeviceId_EventId",
                table: "Telemetry",
                columns: new[] { "DeviceId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Telemetry_ProfileId_DeviceId",
                table: "Telemetry",
                columns: new[] { "ProfileId", "DeviceId" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Login",
                table: "Users",
                column: "Login",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssessmentComponents");

            migrationBuilder.DropTable(
                name: "AssessmentDefects");

            migrationBuilder.DropTable(
                name: "AssessmentReasons");

            migrationBuilder.DropTable(
                name: "AssessmentTelemetry");

            migrationBuilder.DropTable(
                name: "Audit");

            migrationBuilder.DropTable(
                name: "Decisions");

            migrationBuilder.DropTable(
                name: "DeviceCapabilities");

            migrationBuilder.DropTable(
                name: "InspectionChecks");

            migrationBuilder.DropTable(
                name: "InspectionComponents");

            migrationBuilder.DropTable(
                name: "Defects");

            migrationBuilder.DropTable(
                name: "Telemetry");

            migrationBuilder.DropTable(
                name: "Assessments");

            migrationBuilder.DropTable(
                name: "StationComponents");

            migrationBuilder.DropTable(
                name: "Assignments");

            migrationBuilder.DropTable(
                name: "DeviceProfiles");

            migrationBuilder.DropTable(
                name: "Inspections");

            migrationBuilder.DropTable(
                name: "ComponentTypes");

            migrationBuilder.DropTable(
                name: "Devices");

            migrationBuilder.DropTable(
                name: "Stations");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
