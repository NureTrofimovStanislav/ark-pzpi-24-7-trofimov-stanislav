namespace Monitoring.Api.Features.Devices;

public static class DeviceValidator
{
    public static Dictionary<string, string[]> Validate(CreateDevice? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(input?.Code) || input.Code.Length > 64 ||
            !input.Code.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.'))
        {
            errors["code"] = ["Code must contain 1–64 ASCII letters, digits, '.', '_' or '-'."];
        }

        if (string.IsNullOrWhiteSpace(input?.Model) || input.Model.Trim().Length > 120)
        {
            errors["model"] = ["Model is required (max 120)."];
        }

        return errors;
    }
}
