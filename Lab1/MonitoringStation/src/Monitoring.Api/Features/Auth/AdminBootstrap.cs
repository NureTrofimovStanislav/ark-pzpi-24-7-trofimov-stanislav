using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Auth;

public static class AdminBootstrap
{
    public static async Task InitializeAdministratorAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (await db.Users.AnyAsync(user => user.Role == AuthRoles.Administrator))
        {
            if (!await db.Users.AnyAsync(user => user.Role == AuthRoles.Administrator && user.Active))
            {
                throw new InvalidOperationException("No active administrator. Existing credentials were not changed.");
            }

            return;
        }

        var login = app.Configuration["Bootstrap:Login"]?.Trim();
        var password = app.Configuration["Bootstrap:Password"];

        if (string.IsNullOrWhiteSpace(login) || login.Length > 120 ||
            !AuthValidator.ValidPassword(password) || password is null)
        {
            throw new InvalidOperationException("Initial administrator credentials are required in configuration.");
        }

        if (await db.Users.AnyAsync(user => user.Login == login))
        {
            throw new InvalidOperationException("Bootstrap login already belongs to another user.");
        }

        var user = new AppUser
        {
            Login = login,
            Role = AuthRoles.Administrator,
            Active = true,
            CreatedAtUtc = DateTime.UtcNow,
            AuthenticationVersion = 1
        };

        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        UserAudit.Add(db, null, user.Id, "AdministratorBootstrapped");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
