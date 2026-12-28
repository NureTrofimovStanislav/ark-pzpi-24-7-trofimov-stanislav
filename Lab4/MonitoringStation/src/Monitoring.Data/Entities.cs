
namespace Monitoring.Data;

public class Station
{
    public long Id { get; set; }
    public long ReadinessEvidenceVersion { get; set; } = 1;

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Location { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RetiredAtUtc { get; set; }
}

public class ComponentType
{
    public long Id { get; set; }

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";

    public bool Active { get; set; }
}

public class StationComponent
{
    public long StationId { get; set; }
    public long ComponentTypeId { get; set; }

    public int RequiredQuantity { get; set; }
    public int ActualQuantity { get; set; }
}

public class AppUser
{
    public long Id { get; set; }

    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public long AuthenticationVersion { get; set; } = 1;

    public string Role { get; set; } = "";
    public bool Active { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

public class Inspection
{
    public long Id { get; set; }

    public long StationId { get; set; }
    public long InspectorId { get; set; }

    public DateTime InspectedAtUtc { get; set; }
    public DateTime RecordedAtUtc { get; set; }

    public string Status { get; set; } = "";
    public string? Notes { get; set; }
}

public class InspectionCheck
{
    public long InspectionId { get; set; }

    public string CheckType { get; set; } = "";
    public string Result { get; set; } = "";
    public string? Note { get; set; }
}

public class InspectionComponent
{
    public long InspectionId { get; set; }
    public long ComponentTypeId { get; set; }

    public int RequiredQuantity { get; set; }
    public int ActualQuantity { get; set; }
}

public class Defect
{
    public long Id { get; set; }

    public long StationId { get; set; }
    public long? InspectionId { get; set; }
    public long? ComponentTypeId { get; set; }

    public string Description { get; set; } = "";
    public bool IsBlocking { get; set; }

    public DateTime ReportedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public string? ClosureReason { get; set; }

    public long ReportedById { get; set; }
    public long? ClosedById { get; set; }
}

public class IoTDevice
{
    public long Id { get; set; }

    public string Code { get; set; } = "";
    public string Model { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RetiredAtUtc { get; set; }
}

public class DeviceAssignment
{
    public long Id { get; set; }

    public long StationId { get; set; }
    public long DeviceId { get; set; }

    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
}

public class DeviceProfile
{
    public long Id { get; set; }
    public long DeviceId { get; set; }

    public int Version { get; set; }
    public DateTime RecordedAtUtc { get; set; }

    public string CalibrationStatus { get; set; } = "";
    public DateTime? CalibrationAtUtc { get; set; }

    public string? Notes { get; set; }
}

public class DeviceCapability
{
    public long ProfileId { get; set; }

    public string MeasurementKind { get; set; } = "";
    public string? SensorDescription { get; set; }
    public string Unit { get; set; } = "";

    public double? RangeMin { get; set; }
    public double? RangeMax { get; set; }

    public double? DeclaredAccuracy { get; set; }
    public string? AccuracyUnit { get; set; }
    public string? AccuracyBasis { get; set; }

    public bool DemonstrationOnly { get; set; }
}

public class Telemetry
{
    public long Id { get; set; }

    public long AssignmentId { get; set; }
    public long DeviceId { get; set; }
    public long ProfileId { get; set; }

    public string EventId { get; set; } = "";

    public DateTime ObservedAtUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; }

    public double? TemperatureC { get; set; }
    public double? VoltageV { get; set; }
    public bool? EnclosureOpen { get; set; }
    public bool? SelfTestPassed { get; set; }

    public string QualityCode { get; set; } = "";
    public string? QualityNote { get; set; }
}

public class ReadinessAssessment
{
    public long Id { get; set; }
    public long StationId { get; set; }
    public long ReadinessEvidenceVersion { get; set; }

    public DateTime AssessedAtUtc { get; set; }

    public string Outcome { get; set; } = "";
    public string RuleVersion { get; set; } = "";

    public long? InspectionId { get; set; }
}

public class AssessmentReason
{
    public long AssessmentId { get; set; }
    public int ReasonOrdinal { get; set; }

    public string ReasonCode { get; set; } = "";
    public string? Details { get; set; }
}

public class AssessmentTelemetry
{
    public long AssessmentId { get; set; }
    public long TelemetryId { get; set; }
}

public class AssessmentComponent
{
    public long AssessmentId { get; set; }
    public long ComponentTypeId { get; set; }

    public int RequiredQuantity { get; set; }
    public int ActualQuantity { get; set; }
}

public class AssessmentDefect
{
    public long AssessmentId { get; set; }
    public long DefectId { get; set; }

    public bool WasBlocking { get; set; }
}

public class AdmissionDecision
{
    public long Id { get; set; }

    public long StationId { get; set; }
    public long AssessmentId { get; set; }
    public long DecidedById { get; set; }

    public string Decision { get; set; } = "";
    public string Reason { get; set; } = "";

    public DateTime DecidedAtUtc { get; set; }
}

public class AuditEntry
{
    public long Id { get; set; }
    public long? ActorId { get; set; }

    public string Action { get; set; } = "";

    public string TargetType { get; set; } = "";
    public string TargetId { get; set; } = "";

    public DateTime OccurredAtUtc { get; set; }

    public string? Details { get; set; }
}

