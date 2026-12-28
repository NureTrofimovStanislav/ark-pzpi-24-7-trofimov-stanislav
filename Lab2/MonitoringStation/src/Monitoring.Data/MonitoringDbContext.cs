
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Monitoring.Data;

public sealed class MonitoringDbContext(
    DbContextOptions<MonitoringDbContext> options
) : DbContext(options)
{
    // Stations and components

    public DbSet<Station> Stations => Set<Station>();
    public DbSet<ComponentType> ComponentTypes => Set<ComponentType>();
    public DbSet<StationComponent> StationComponents => Set<StationComponent>();

    // Users

    public DbSet<AppUser> Users => Set<AppUser>();

    // Inspections and defects

    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<InspectionCheck> InspectionChecks => Set<InspectionCheck>();
    public DbSet<InspectionComponent> InspectionComponents => Set<InspectionComponent>();
    public DbSet<Defect> Defects => Set<Defect>();

    // IoT devices and telemetry

    public DbSet<IoTDevice> Devices => Set<IoTDevice>();
    public DbSet<DeviceAssignment> Assignments => Set<DeviceAssignment>();
    public DbSet<DeviceProfile> DeviceProfiles => Set<DeviceProfile>();
    public DbSet<DeviceCapability> DeviceCapabilities => Set<DeviceCapability>();
    public DbSet<Telemetry> Telemetry => Set<Telemetry>();

    // Readiness assessments

    public DbSet<ReadinessAssessment> Assessments => Set<ReadinessAssessment>();
    public DbSet<AssessmentReason> AssessmentReasons => Set<AssessmentReason>();
    public DbSet<AssessmentTelemetry> AssessmentTelemetry => Set<AssessmentTelemetry>();
    public DbSet<AssessmentComponent> AssessmentComponents => Set<AssessmentComponent>();
    public DbSet<AssessmentDefect> AssessmentDefects => Set<AssessmentDefect>();

    // Decisions and audit

    public DbSet<AdmissionDecision> Decisions => Set<AdmissionDecision>();
    public DbSet<AuditEntry> Audit => Set<AuditEntry>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // UTC converters

        var utc = new ValueConverter<DateTime, string>(
            value => FormatUtc(value),
            value => ParseUtc(value)
        );

        var utcDateTime = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        );


        // =========================================================
        // STATIONS AND COMPONENTS
        // =========================================================

        modelBuilder.Entity<Station>(entity =>
        {
            entity.Property(x => x.ReadinessEvidenceVersion).HasDefaultValue(1L);
            entity.Property(x => x.CreatedAtUtc)
                .HasConversion(utcDateTime);

            entity.Property(x => x.RetiredAtUtc)
                .HasConversion(utcDateTime);

            entity.HasIndex(x => x.Code)
                .IsUnique();

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Station_CodeName",
                "length(trim(Code)) > 0 AND length(trim(Name)) > 0"
            ));
        });


        modelBuilder.Entity<ComponentType>(entity =>
        {
            entity.HasIndex(x => x.Code)
                .IsUnique();

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_ComponentType_CodeName",
                "length(trim(Code)) > 0 AND length(trim(Name)) > 0"
            ));
        });


        modelBuilder.Entity<StationComponent>(entity =>
        {
            entity.HasKey(x => new
            {
                x.StationId,
                x.ComponentTypeId
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ComponentType>()
                .WithMany()
                .HasForeignKey(x => x.ComponentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_StationComponent_Quantities",
                "RequiredQuantity >= 0 AND ActualQuantity >= 0"
            ));
        });


        // =========================================================
        // USERS
        // =========================================================

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.Property(x => x.AuthenticationVersion)
                .HasDefaultValue(1L);

            entity.HasIndex(x => x.Login)
                .IsUnique();

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_User_Fields",
                "length(trim(Login)) > 0 AND " +
                "length(trim(PasswordHash)) > 0 AND " +
                "length(trim(Role)) > 0"
            ));
        });


        // =========================================================
        // INSPECTIONS AND DEFECTS
        // =========================================================

        modelBuilder.Entity<Inspection>(entity =>
        {
            entity.HasAlternateKey(x => new
            {
                x.Id,
                x.StationId
            });

            entity.HasIndex(x => new
            {
                x.StationId,
                x.InspectedAtUtc
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.InspectorId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<InspectionCheck>(entity =>
        {
            entity.HasKey(x => new
            {
                x.InspectionId,
                x.CheckType
            });

            entity.HasOne<Inspection>()
                .WithMany()
                .HasForeignKey(x => x.InspectionId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<InspectionComponent>(entity =>
        {
            entity.HasKey(x => new
            {
                x.InspectionId,
                x.ComponentTypeId
            });

            entity.HasOne<Inspection>()
                .WithMany()
                .HasForeignKey(x => x.InspectionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ComponentType>()
                .WithMany()
                .HasForeignKey(x => x.ComponentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_InspectionComponent_Quantities",
                "RequiredQuantity >= 0 AND ActualQuantity >= 0"
            ));
        });


        modelBuilder.Entity<Defect>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.StationId,
                x.ClosedAtUtc
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Inspection>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.InspectionId,
                    x.StationId
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.StationId
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<StationComponent>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.StationId,
                    x.ComponentTypeId
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.ClosedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Defect_Closure",
                "length(trim(Description)) > 0 AND " +
                "((ClosedAtUtc IS NULL AND " +
                "ClosureReason IS NULL AND " +
                "ClosedById IS NULL) OR " +
                "(ClosedAtUtc IS NOT NULL AND " +
                "ClosedAtUtc >= ReportedAtUtc AND " +
                "ClosureReason IS NOT NULL AND " +
                "length(trim(ClosureReason)) > 0 AND " +
                "ClosedById IS NOT NULL))"
            ));
        });


        // =========================================================
        // IOT DEVICES AND TELEMETRY
        // =========================================================

        modelBuilder.Entity<IoTDevice>(entity =>
        {
            entity.HasIndex(x => x.Code)
                .IsUnique();

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Device_CodeModel",
                "length(trim(Code)) > 0 AND length(trim(Model)) > 0"
            ));
        });


        modelBuilder.Entity<DeviceAssignment>(entity =>
        {
            entity.Property(x => x.StartedAtUtc)
                .HasConversion(utc);

            entity.Property(x => x.EndedAtUtc)
                .HasConversion(utc);

            entity.HasAlternateKey(x => new
            {
                x.Id,
                x.DeviceId
            });

            entity.HasIndex(x => new
            {
                x.DeviceId,
                x.StartedAtUtc
            });

            entity.HasIndex(x => new
            {
                x.StationId,
                x.StartedAtUtc
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<IoTDevice>()
                .WithMany()
                .HasForeignKey(x => x.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Assignment_Interval",
                "EndedAtUtc IS NULL OR EndedAtUtc > StartedAtUtc"
            ));
        });


        modelBuilder.Entity<DeviceProfile>(entity =>
        {
            entity.HasAlternateKey(x => new
            {
                x.Id,
                x.DeviceId
            });

            entity.HasIndex(x => new
            {
                x.DeviceId,
                x.Version
            })
            .IsUnique();

            entity.HasOne<IoTDevice>()
                .WithMany()
                .HasForeignKey(x => x.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Profile_Version",
                "Version > 0"
            ));
        });


        modelBuilder.Entity<DeviceCapability>(entity =>
        {
            entity.HasKey(x => new
            {
                x.ProfileId,
                x.MeasurementKind
            });

            entity.HasOne<DeviceProfile>()
                .WithMany()
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Capability_Range",
                "length(trim(MeasurementKind)) > 0 AND " +
                "length(trim(Unit)) > 0 AND " +
                "(RangeMin IS NULL OR RangeMax IS NULL OR RangeMin <= RangeMax) AND " +
                "(DeclaredAccuracy IS NULL OR DeclaredAccuracy >= 0)"
            ));
        });


        modelBuilder.Entity<Telemetry>(entity =>
        {
            entity.Property(x => x.ObservedAtUtc)
                .HasConversion(utc);

            entity.Property(x => x.ReceivedAtUtc)
                .HasConversion(utc);

            entity.HasIndex(x => new
            {
                x.DeviceId,
                x.EventId
            })
            .IsUnique();

            entity.HasIndex(x => new
            {
                x.AssignmentId,
                x.ObservedAtUtc,
                x.Id
            });

            entity.HasOne<DeviceAssignment>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.AssignmentId,
                    x.DeviceId
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.DeviceId
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<DeviceProfile>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.ProfileId,
                    x.DeviceId
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.DeviceId
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Telemetry_Required",
                "length(trim(EventId)) > 0 AND " +
                "length(trim(QualityCode)) > 0"
            ));
        });


        // =========================================================
        // READINESS ASSESSMENTS
        // =========================================================

        modelBuilder.Entity<ReadinessAssessment>(entity =>
        {
            entity.HasAlternateKey(x => new
            {
                x.Id,
                x.StationId
            });

            entity.HasIndex(x => new
            {
                x.StationId,
                x.AssessedAtUtc
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Inspection>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.InspectionId,
                    x.StationId
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.StationId
                })
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<AssessmentReason>(entity =>
        {
            entity.HasKey(x => new
            {
                x.AssessmentId,
                x.ReasonCode,
                x.ReasonOrdinal
            });

            entity.HasOne<ReadinessAssessment>()
                .WithMany()
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<AssessmentTelemetry>(entity =>
        {
            entity.HasKey(x => new
            {
                x.AssessmentId,
                x.TelemetryId
            });

            entity.HasOne<ReadinessAssessment>()
                .WithMany()
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Telemetry>()
                .WithMany()
                .HasForeignKey(x => x.TelemetryId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<AssessmentComponent>(entity =>
        {
            entity.HasKey(x => new
            {
                x.AssessmentId,
                x.ComponentTypeId
            });

            entity.HasOne<ReadinessAssessment>()
                .WithMany()
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ComponentType>()
                .WithMany()
                .HasForeignKey(x => x.ComponentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table => table.HasCheckConstraint(
                "CK_AssessmentComponent_Quantities",
                "RequiredQuantity >= 0 AND ActualQuantity >= 0"
            ));
        });


        modelBuilder.Entity<AssessmentDefect>(entity =>
        {
            entity.HasKey(x => new
            {
                x.AssessmentId,
                x.DefectId
            });

            entity.HasOne<ReadinessAssessment>()
                .WithMany()
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Defect>()
                .WithMany()
                .HasForeignKey(x => x.DefectId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        // =========================================================
        // DECISIONS AND AUDIT
        // =========================================================

        modelBuilder.Entity<AdmissionDecision>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.StationId,
                x.DecidedAtUtc
            });

            entity.HasOne<Station>()
                .WithMany()
                .HasForeignKey(x => x.StationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ReadinessAssessment>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.AssessmentId,
                    x.StationId
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.StationId
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.DecidedById)
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }


    // =============================================================
    // UTC CONVERSION
    // =============================================================

    public static string FormatUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Assignment times must be UTC."
            );
        }

        return value.ToString(
            "yyyy-MM-dd HH:mm:ss.fffffff",
            CultureInfo.InvariantCulture
        );
    }


    public static DateTime ParseUtc(string value)
    {
        return DateTime.ParseExact(
            value,
            "yyyy-MM-dd HH:mm:ss.fffffff",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal |
            DateTimeStyles.AdjustToUniversal
        );
    }
}

