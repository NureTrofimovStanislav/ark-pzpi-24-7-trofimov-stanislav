namespace Monitoring.Api.Features.Defects;

public static class DefectValidator
{
    public static Dictionary<string, string[]> Validate(CreateDefect? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input is null)
        {
            errors["defect"] = ["Request body is required."];
            return errors;
        }

        if (input.StationId <= 0 || input.ReportedById <= 0 ||
            input.InspectionId is <= 0 || input.ComponentTypeId is <= 0)
        {
            errors["references"] = ["Reference IDs must be positive."];
        }

        if (string.IsNullOrWhiteSpace(input.Description))
        {
            errors["description"] = ["Description is required."];
        }

        if (input.IsBlocking is null)
        {
            errors["isBlocking"] = ["Blocking flag is required."];
        }

        return errors;
    }
}
