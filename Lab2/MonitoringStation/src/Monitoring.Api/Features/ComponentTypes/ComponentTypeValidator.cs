namespace Monitoring.Api.Features.ComponentTypes;

public static class ComponentTypeValidator
{
    public static Dictionary<string, string[]> Validate(
        CreateComponentType? input
    )
    {
        var errors = new Dictionary<string, string[]>();

        if (input is null)
        {
            errors["componentType"] =
            [
                "Request body is required."
            ];

            return errors;
        }

        if (
            string.IsNullOrWhiteSpace(input.Code) ||
            input.Code.Length > 64 ||
            !input.Code.All(character =>
                char.IsAsciiLetterOrDigit(character) ||
                character is '-' or '_' or '.'
            )
        )
        {
            errors["code"] =
            [
                "Code must contain 1–64 ASCII letters, " +
                "digits, '.', '_' or '-'."
            ];
        }

        if (
            string.IsNullOrWhiteSpace(input.Name) ||
            input.Name.Trim().Length > 120
        )
        {
            errors["name"] =
            [
                "Name is required (max 120)."
            ];
        }

        return errors;
    }
}
