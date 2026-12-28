namespace Monitoring.Api.Features.Stations;

public static class StationValidator
{
    public static Dictionary<string, string[]> Validate(
        CreateStation? input
    )
    {
        var errors = new Dictionary<string, string[]>();

        if (
            input is null ||
            string.IsNullOrWhiteSpace(input.Code) ||
            input.Code.Length > 64 ||
            !input.Code.All(character =>
                char.IsAsciiLetterOrDigit(character) ||
                character is '-' or '_' or '.'
            ) ||
            string.IsNullOrWhiteSpace(input.Name) ||
            input.Name.Trim().Length > 120 ||
            input.Location?.Length > 160
        )
        {
            errors["station"] =
            [
                "Code must contain 1–64 ASCII letters, " +
                "digits, '.', '_' or '-'; " +
                "name is required (max 120); " +
                "location max 160."
            ];
        }

        return errors;
    }
}
