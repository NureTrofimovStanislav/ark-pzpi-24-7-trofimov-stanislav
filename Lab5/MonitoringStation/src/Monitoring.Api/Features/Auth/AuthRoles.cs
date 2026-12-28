using System.Security.Claims;

namespace Monitoring.Api.Features.Auth;

public static class AuthRoles
{
    public const string Administrator = "Administrator";
    public const string Inspector = "Inspector";
    public const string Operator = "Operator";
    public const string InspectionWrite = "InspectionWrite";
    public const string ReadinessWrite = "ReadinessWrite";

    public static bool IsValid(string? role)
    {
        return role is Administrator or Inspector or Operator;
    }

    public static long ActorId(ClaimsPrincipal user)
    {
        return long.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Authenticated user ID is missing."));
    }
}
