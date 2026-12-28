using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Users;

public static class UserValidator
{
    public static Dictionary<string, string[]> Validate(CreateUser? input)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(input?.Login) || input.Login.Trim().Length > 120)
        {
            errors["login"] = ["Login is required (max 120)."];
        }

        if (string.IsNullOrWhiteSpace(input?.Password) || input.Password.Length > 1024)
        {
            errors["password"] = ["Password is required (max 1024)."];
        }

        if (!AuthRoles.IsValid(input?.Role))
        {
            errors["role"] = ["Role must be Administrator, Inspector or Operator."];
        }

        return errors;
    }
}

