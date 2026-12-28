namespace Monitoring.Api.Features.DeviceProfiles;

public static class DeviceProfileValidator
{
    public static Dictionary<string, string[]> Validate(CreateDeviceProfile? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input is null)
        {
            errors["profile"] = ["Request body is required."];
            return errors;
        }

        if (input.DeviceId <= 0 || input.Version <= 0)
        {
            errors["identity"] = ["Device ID and version must be positive."];
        }

        if (string.IsNullOrWhiteSpace(input.CalibrationStatus))
        {
            errors["calibrationStatus"] = ["Calibration status is required."];
        }

        if (input.CalibrationAtUtc.HasValue && input.CalibrationAtUtc.Value.Kind != DateTimeKind.Utc)
        {
            errors["calibrationAtUtc"] = ["Use a UTC timestamp ending in Z."];
        }

        if (input.Capabilities is null || input.Capabilities.Any(capability => !IsValid(capability)))
        {
            errors["capabilities"] = ["Supply capabilities with kind, unit, valid range, accuracy and demo flag."];
        }
        else if (input.Capabilities.Select(capability => capability!.MeasurementKind!.Trim()).Distinct().Count() !=
            input.Capabilities.Count)
        {
            errors["capabilities"] = ["Measurement kinds must be unique within a profile."];
        }

        return errors;
    }

    private static bool IsValid(DeviceCapabilityInput? capability)
    {
        if (capability is null || string.IsNullOrWhiteSpace(capability.MeasurementKind) ||
            string.IsNullOrWhiteSpace(capability.Unit) || capability.DemonstrationOnly is null)
        {
            return false;
        }

        return IsFinite(capability.RangeMin) &&
            IsFinite(capability.RangeMax) &&
            IsFinite(capability.DeclaredAccuracy) &&
            !(capability.RangeMin > capability.RangeMax) &&
            !(capability.DeclaredAccuracy < 0);
    }

    private static bool IsFinite(double? value)
    {
        return !value.HasValue || double.IsFinite(value.Value);
    }
}
