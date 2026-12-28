using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.ComponentTypes;

public static class ComponentTypeHandlers
{
    public static async Task<IResult> GetAllAsync(
        MonitoringDbContext db
    )
    {
        var componentTypes = await db.ComponentTypes
            .AsNoTracking()
            .OrderBy(componentType => componentType.Id)
            .Select(ComponentTypeMapper.Projection)
            .ToListAsync();

        return Results.Ok(componentTypes);
    }


    public static async Task<IResult> GetByIdAsync(
        long id,
        MonitoringDbContext db
    )
    {
        var componentType = await db.ComponentTypes
            .AsNoTracking()
            .Where(componentType => componentType.Id == id)
            .Select(ComponentTypeMapper.Projection)
            .SingleOrDefaultAsync();

        if (componentType is null)
        {
            return Results.Problem(
                statusCode: 404,
                title: "Component type not found"
            );
        }

        return Results.Ok(componentType);
    }


    public static async Task<IResult> CreateAsync(
        CreateComponentType? input,
        MonitoringDbContext db
    )
    {
        var errors = ComponentTypeValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var entity = new ComponentType
        {
            Code = input!.Code!,
            Name = input.Name!.Trim(),
            Active = true
        };

        db.ComponentTypes.Add(entity);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException
            {
                SqliteErrorCode: 19,
                SqliteExtendedErrorCode: 2067
            })
        {
            return Results.Problem(
                statusCode: 409,
                title: "Component type code already exists"
            );
        }

        return Results.Created(
            $"/api/component-types/{entity.Id}",
            entity.ToResponse()
        );
    }
}
