using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Api.Features.Auth;
using Monitoring.Data;

namespace Monitoring.Api.Features.Users;

public static class UserHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var users = await db.Users
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .Select(UserMapper.Projection)
            .ToListAsync();

        return Results.Ok(users);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(UserMapper.Projection)
            .SingleOrDefaultAsync();

        if (user is null)
        {
            return Results.Problem(statusCode: 404, title: "User not found");
        }

        return Results.Ok(user);
    }

    public static async Task<IResult> CreateAsync(
        CreateUser? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        var errors = UserValidator.Validate(input);

        if (errors.Count > 0 || input?.Login is not string login ||
            input.Password is not string password || input.Role is not string role)
        {
            return Results.ValidationProblem(errors);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var actorId = AuthRoles.ActorId(principal);

        if (!await IsActiveAdministratorAsync(db, actorId))
        {
            return Results.Problem(statusCode: 403, title: "Administrator required");
        }

        var user = new AppUser
        {
            Login = login.Trim(),
            Role = role.Trim(),
            Active = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();

            UserAudit.Add(db, actorId, user.Id, "UserCreated", $"Role: {user.Role}");
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException
            {
                SqliteErrorCode: 19,
                SqliteExtendedErrorCode: 2067
            })
        {
            return Results.Problem(statusCode: 409, title: "Login already exists");
        }

        return Results.Created($"/api/users/{user.Id}", user.ToResponse());
    }

    public static async Task<IResult> ChangeRoleAsync(
        long id,
        ChangeUserRole? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        if (input?.Role is not string role || !AuthRoles.IsValid(role))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["role"] = ["Role must be Administrator, Inspector or Operator."]
            });
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var actorId = AuthRoles.ActorId(principal);

        if (!await IsActiveAdministratorAsync(db, actorId))
        {
            return Results.Problem(statusCode: 403, title: "Administrator required");
        }

        var user = await db.Users.FindAsync(id);

        if (user is null)
        {
            return Results.Problem(statusCode: 404, title: "User not found");
        }

        if (user.Role == role)
        {
            return Results.Ok(user.ToResponse());
        }

        if (role != AuthRoles.Administrator && await IsLastActiveAdministratorAsync(db, user))
        {
            return Results.Problem(statusCode: 409, title: "Cannot demote the last active administrator");
        }

        var oldRole = user.Role;
        user.Role = role;

        UserAudit.Add(db, actorId, id, "UserRoleChanged", $"Role: {oldRole} -> {role}");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(user.ToResponse());
    }

    public static async Task<IResult> SetActiveAsync(
        long id,
        SetUserActive? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        if (input?.Active is not bool active)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["active"] = ["Active is required."]
            });
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var actorId = AuthRoles.ActorId(principal);

        if (!await IsActiveAdministratorAsync(db, actorId))
        {
            return Results.Problem(statusCode: 403, title: "Administrator required");
        }

        var user = await db.Users.FindAsync(id);

        if (user is null)
        {
            return Results.Problem(statusCode: 404, title: "User not found");
        }

        if (user.Active == active)
        {
            return Results.Ok(user.ToResponse());
        }

        if (!active && await IsLastActiveAdministratorAsync(db, user))
        {
            return Results.Problem(statusCode: 409, title: "Cannot deactivate the last active administrator");
        }

        if (!active)
        {
            user.AuthenticationVersion = checked(user.AuthenticationVersion + 1);
        }

        user.Active = active;

        UserAudit.Add(db, actorId, id, active ? "UserActivated" : "UserDeactivated");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(user.ToResponse());
    }

    private static Task<bool> IsActiveAdministratorAsync(MonitoringDbContext db, long actorId)
    {
        return db.Users.AnyAsync(user =>
            user.Id == actorId && user.Active && user.Role == AuthRoles.Administrator);
    }

    private static async Task<bool> IsLastActiveAdministratorAsync(MonitoringDbContext db, AppUser user)
    {
        if (!user.Active || user.Role != AuthRoles.Administrator)
        {
            return false;
        }

        return !await db.Users.AnyAsync(other =>
            other.Id != user.Id && other.Active && other.Role == AuthRoles.Administrator);
    }
}
