using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Monitoring.Api.Features.Auth;
using Monitoring.Data;

namespace Monitoring.Api.Configuration;

public static class AuthenticationConfiguration
{
    public static void ConfigureAuthentication(this WebApplicationBuilder builder)
    {
        var settings = JwtSettings.FromConfiguration(builder.Configuration);
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<LoginAttemptLimiter>();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = settings.Key,
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateCurrentUserAsync,
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        await Results.Problem(statusCode: 401, title: "Authentication required")
                            .ExecuteAsync(context.HttpContext);
                    },
                    OnForbidden = context => Results.Problem(
                        statusCode: 403,
                        title: "Permission denied"
                    ).ExecuteAsync(context.HttpContext)
                };
            });

        builder.Services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireRole(AuthRoles.Administrator, AuthRoles.Inspector, AuthRoles.Operator)
                .Build();

            options.AddPolicy(AuthRoles.Administrator, policy =>
                policy.RequireRole(AuthRoles.Administrator));

            options.AddPolicy(AuthRoles.InspectionWrite, policy =>
                policy.RequireRole(AuthRoles.Administrator, AuthRoles.Inspector));

            options.AddPolicy(AuthRoles.ReadinessWrite, policy =>
                policy.RequireRole(AuthRoles.Administrator, AuthRoles.Operator));
        });
    }

    private static async Task ValidateCurrentUserAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;

        if (!long.TryParse(principal?.FindFirstValue("sub"), out var userId) ||
            !long.TryParse(principal?.FindFirstValue("av"), out var version))
        {
            context.Fail("Invalid token identity.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<MonitoringDbContext>();
        var user = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == userId);

        if (user is null || !user.Active || !AuthRoles.IsValid(user.Role) ||
            user.AuthenticationVersion != version)
        {
            context.Fail("User or token is no longer valid.");
            return;
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role)
        };

        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            JwtBearerDefaults.AuthenticationScheme
        ));
    }
}
