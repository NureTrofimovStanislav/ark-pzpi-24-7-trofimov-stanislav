namespace Monitoring.Api.Features.Inspections;

public static class InspectionValidator
{
    public static Dictionary<string, string[]> Validate(CreateInspection? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input is null)
        {
            errors["inspection"] = ["Request body is required."];
            return errors;
        }

        if (input.StationId <= 0 || input.InspectorId <= 0)
        {
            errors["references"] = ["Station and inspector IDs must be positive."];
        }

        if (input.InspectedAtUtc?.Kind != DateTimeKind.Utc)
        {
            errors["inspectedAtUtc"] = ["A UTC timestamp ending in Z is required."];
        }
        else if (input.InspectedAtUtc > DateTime.UtcNow)
        {
            errors["inspectedAtUtc"] = ["Inspection time must not be in the future."];
        }

        if (input.Status?.Trim() is not ("InProgress" or "Completed"))
        {
            errors["status"] = ["Status must be InProgress or Completed."];
        }

        if (input.Checks is null || input.Checks.Any(check =>
            check is null || string.IsNullOrWhiteSpace(check.CheckType) || string.IsNullOrWhiteSpace(check.Result)))
        {
            errors["checks"] = ["Supply an array of checks with nonempty checkType and result."];
        }
        else if (input.Checks.Select(check => check!.CheckType!.Trim()).Distinct().Count() != input.Checks.Count)
        {
            errors["checks"] = ["Check types must be unique."];
        }
        else if (input.Checks.Any(check => check!.Result!.Trim() is not ("Passed" or "Failed" or "NotChecked")))
        {
            errors["checks"] = ["Check result must be Passed, Failed, or NotChecked."];
        }

        if (input.Components is null || input.Components.Any(component =>
            component is null || component.ComponentTypeId <= 0 ||
            component.RequiredQuantity is null or < 0 || component.ActualQuantity is null or < 0))
        {
            errors["components"] = ["Supply an array with positive type IDs and nonnegative quantities."];
        }
        else if (input.Components.Select(component => component!.ComponentTypeId).Distinct().Count() !=
            input.Components.Count)
        {
            errors["components"] = ["Component types must be unique."];
        }

        return errors;
    }
}
