namespace Monitoring.Api.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", AuthHandlers.LoginAsync)
            .AllowAnonymous()
            .Produces<LoginResponse>(200)
            .ProducesValidationProblem()
            .ProducesProblem(401)
            .ProducesProblem(429);

        group.MapPost("/change-password", AuthHandlers.ChangePasswordAsync)
            .RequireAuthorization()
            .Produces(204)
            .ProducesValidationProblem()
            .ProducesProblem(401);
    }
}
