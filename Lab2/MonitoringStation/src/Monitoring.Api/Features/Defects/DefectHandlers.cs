using System.Security.Claims;
using Monitoring.Api.Features.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Defects;

public static class DefectHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Defects
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(DefectMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Defects
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(DefectMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Defect not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> CreateAsync(
        CreateDefect? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        var errors = DefectValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var request = input!;

        if (request.ReportedById != AuthRoles.ActorId(principal))
        {
            return Results.Problem(statusCode: 403, title: "Author must match the authenticated user");
        }
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            if (!await db.Stations.AnyAsync(station => station.Id == request.StationId) ||
                !await db.Users.AnyAsync(user => user.Id == request.ReportedById))
            {
                return Results.Problem(statusCode: 404, title: "Station or reporter not found");
            }

            if (request.InspectionId is long inspectionId)
            {
                var inspection = await db.Inspections.FindAsync(inspectionId);

                if (inspection is null)
                {
                    return Results.Problem(statusCode: 404, title: "Inspection not found");
                }

                if (inspection.StationId != request.StationId)
                {
                    return Results.Problem(statusCode: 409, title: "Inspection belongs to another station");
                }
            }

            if (request.ComponentTypeId is long typeId)
            {
                if (!await db.ComponentTypes.AnyAsync(type => type.Id == typeId))
                {
                    return Results.Problem(statusCode: 404, title: "Component type not found");
                }

                if (!await db.StationComponents.AnyAsync(component =>
                    component.StationId == request.StationId && component.ComponentTypeId == typeId))
                {
                    return Results.Problem(statusCode: 409, title: "Component type is not assigned to station");
                }
            }

            var defect = new Defect
            {
                StationId = request.StationId,
                InspectionId = request.InspectionId,
                ComponentTypeId = request.ComponentTypeId,
                Description = request.Description!.Trim(),
                IsBlocking = request.IsBlocking.GetValueOrDefault(),
                ReportedAtUtc = DateTime.UtcNow,
                ReportedById = request.ReportedById
            };

            db.Defects.Add(defect);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.Created($"/api/defects/{defect.Id}", defect.ToResponse());
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            return Results.Problem(statusCode: 409, title: "Concurrent database change; retry request");
        }
    }

}
