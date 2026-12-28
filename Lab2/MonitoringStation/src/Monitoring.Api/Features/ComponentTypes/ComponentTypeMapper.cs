using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.ComponentTypes;

public static class ComponentTypeMapper
{
    public static readonly
        Expression<Func<ComponentType, ComponentTypeResponse>>
        Projection = componentType => new ComponentTypeResponse(
            componentType.Id,
            componentType.Code,
            componentType.Name,
            componentType.Active
        );

    private static readonly Func<ComponentType, ComponentTypeResponse>
        Map = Projection.Compile();

    public static ComponentTypeResponse ToResponse(
        this ComponentType componentType
    )
    {
        return Map(componentType);
    }
}
