using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.Users;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(AuthRoles.Administrator)
            .ProducesProblem(401)
            .ProducesProblem(403);

        users.MapGet("/", UserHandlers.GetAllAsync)
            .Produces<List<UserResponse>>(200);

        users.MapGet("/{id:long}", UserHandlers.GetByIdAsync)
            .Produces<UserResponse>(200)
            .ProducesProblem(404);

        users.MapPost("/", UserHandlers.CreateAsync)
            .Produces<UserResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(409);

        users.MapPut("/{id:long}/role", UserHandlers.ChangeRoleAsync)
            .Produces<UserResponse>(200)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);

        users.MapPut("/{id:long}/active", UserHandlers.SetActiveAsync)
            .Produces<UserResponse>(200)
            .ProducesValidationProblem()
            .ProducesProblem(404)
            .ProducesProblem(409);
    }
}
