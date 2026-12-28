using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;
using System.Security.Claims;

namespace Monitoring.Api.Features.Auth;

public static class AuthHandlers
{
    private static readonly PasswordHasher<AppUser> Hasher = new();
    private static readonly AppUser DummyUser = new();
    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, Guid.NewGuid().ToString("N"));

    public static async Task<IResult> LoginAsync(
        LoginRequest? input,
        HttpContext context,
        MonitoringDbContext db,
        JwtSettings jwt,
        LoginAttemptLimiter limiter
    )
    {
        var errors = AuthValidator.Validate(input);

        if (errors.Count > 0 || input?.Login is not string login || input.Password is not string password)
        {
            return Results.ValidationProblem(errors);
        }

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        login = login.Trim();

        if (!limiter.TryReserve(ip, login, out var retryAfter, out var attempt))
        {
            context.Response.Headers.RetryAfter = retryAfter.ToString();
            return Results.Problem(statusCode: 429, title: "Too many login attempts");
        }

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(item => item.Login == login);
        var verified = Verify(user ?? DummyUser, user?.PasswordHash ?? DummyHash, password);

        if (!verified || user is null || !user.Active || !AuthRoles.IsValid(user.Role))
        {
            return Results.Problem(statusCode: 401, title: "Invalid credentials");
        }

        if (attempt is not null)
        {
            limiter.ReleaseSuccessful(attempt);
        }

        return Results.Ok(jwt.Issue(user));
    }

    public static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        var errors = AuthValidator.Validate(input);

        if (errors.Count > 0 || input?.CurrentPassword is not string current ||
            input.NewPassword is not string replacement)
        {
            return Results.ValidationProblem(errors);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var actorId = AuthRoles.ActorId(principal);
        var user = await db.Users.FindAsync(actorId);

        if (user is null || !user.Active || !Verify(user, user.PasswordHash, current))
        {
            return Results.Problem(statusCode: 401, title: "Invalid credentials");
        }

        user.PasswordHash = Hasher.HashPassword(user, replacement);
        user.AuthenticationVersion = checked(user.AuthenticationVersion + 1);
        UserAudit.Add(db, actorId, user.Id, "UserPasswordChanged");

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    private static bool Verify(AppUser user, string hash, string password)
    {
        try
        {
            return Hasher.VerifyHashedPassword(user, hash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
