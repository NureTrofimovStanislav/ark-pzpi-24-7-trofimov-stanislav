namespace Monitoring.Api.Features.Auth;

public static class AuthValidator
{
    public static Dictionary<string, string[]> Validate(LoginRequest? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(input?.Login) || input.Login.Trim().Length > 120)
        {
            errors["login"] = ["Login is required (max 120)."];
        }

        if (!ValidPassword(input?.Password))
        {
            errors["password"] = ["Password is required (max 1024)."];
        }

        return errors;
    }

    public static Dictionary<string, string[]> Validate(ChangePasswordRequest? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (!ValidPassword(input?.CurrentPassword))
        {
            errors["currentPassword"] = ["Current password is required (max 1024)."];
        }

        if (!ValidPassword(input?.NewPassword))
        {
            errors["newPassword"] = ["New password is required (max 1024)."];
        }

        return errors;
    }

    public static bool ValidPassword(string? password)
    {
        return !string.IsNullOrWhiteSpace(password) && password.Length <= 1024;
    }
}
