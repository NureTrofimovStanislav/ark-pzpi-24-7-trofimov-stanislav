namespace Monitoring.Api.Features.StationComponents;

public static class StationComponentValidator
{
    public static Dictionary<string, string[]> Validate(SetStationComponent? input)
    {
        var errors = new Dictionary<string, string[]>();
        if (input?.RequiredQuantity is null or < 0) errors["requiredQuantity"] = ["A nonnegative integer is required."];
        if (input?.ActualQuantity is null or < 0) errors["actualQuantity"] = ["A nonnegative integer is required."];
        return errors;
    }
}
