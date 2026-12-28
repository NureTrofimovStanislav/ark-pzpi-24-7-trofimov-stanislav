using Monitoring.Api.Features.Auth;

namespace Monitoring.Api.Features.ComponentTypes;

public static class ComponentTypeEndpoints
{
    public static void MapComponentTypeEndpoints(
        this WebApplication app
    )
    {
        var componentTypes = app
            .MapGroup("/api/component-types")
            .WithTags("ComponentTypes");

        componentTypes
            .MapGet("/", ComponentTypeHandlers.GetAllAsync)
            .Produces<List<ComponentTypeResponse>>(200);

        componentTypes
            .MapGet("/{id:long}", ComponentTypeHandlers.GetByIdAsync)
            .Produces<ComponentTypeResponse>(200)
            .ProducesProblem(404);

        componentTypes
            .MapPost("/", ComponentTypeHandlers.CreateAsync)
            .RequireAuthorization(AuthRoles.Administrator)
            .Produces<ComponentTypeResponse>(201)
            .ProducesValidationProblem()
            .ProducesProblem(409);
    }
}
