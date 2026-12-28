namespace Monitoring.Api.Features.DeviceAssignments;

public static class DeviceAssignmentValidator
{
    public static Dictionary<string, string[]> Validate(CreateDeviceAssignment? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input is null || input.StationId <= 0 || input.DeviceId <= 0)
        {
            errors["references"] = ["Station ID and device ID must be positive."];
        }

        return errors;
    }
}
