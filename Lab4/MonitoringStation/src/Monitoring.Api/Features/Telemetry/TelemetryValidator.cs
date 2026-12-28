namespace Monitoring.Api.Features.Telemetry;

public static class TelemetryValidator
{
    public static Dictionary<string, string[]> Validate(CreateTelemetry? input, DateTime now)
    {
        var errors = new Dictionary<string, string[]>();
        if (input is null)
        {
            errors["body"] = ["Request body is required."];
            return errors;
        }

        if (input.AssignmentId <= 0 || input.DeviceId <= 0 || input.ProfileId <= 0)
        {
            errors["references"] = ["Assignment, device and profile IDs must be positive."];
        }

        if (string.IsNullOrWhiteSpace(input.EventId) || input.EventId.Length > 128)
        {
            errors["eventId"] = ["Event ID is required and must not exceed 128 characters."];
        }

        if (input.ObservedAtUtc?.Kind != DateTimeKind.Utc || input.ObservedAtUtc > now)
        {
            errors["observedAtUtc"] = ["A UTC measurement time not in the future is required."];
        }

        if (input.TemperatureC is double temperature && !double.IsFinite(temperature) ||
            input.VoltageV is double voltage && !double.IsFinite(voltage))
        {
            errors["measurements"] = ["Measurements must be finite numbers or null."];
        }

        if (string.IsNullOrWhiteSpace(input.QualityCode) || input.QualityCode.Length > 128)
        {
            errors["qualityCode"] = ["Quality code is required and must not exceed 128 characters."];
        }

        if (input.QualityNote?.Length > 2048)
        {
            errors["qualityNote"] = ["Quality note must not exceed 2048 characters."];
        }

        return errors;
    }
}
