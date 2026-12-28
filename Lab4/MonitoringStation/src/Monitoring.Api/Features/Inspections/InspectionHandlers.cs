using System.Security.Claims;
using Monitoring.Api.Features.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Inspections;

public static class InspectionHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Inspections
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(InspectionMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Inspections
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(InspectionMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Inspection not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> CreateAsync(
        CreateInspection? input,
        ClaimsPrincipal principal,
        MonitoringDbContext db
    )
    {
        var errors = InspectionValidator.Validate(input);

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var request = input!;

        if (request.InspectorId != AuthRoles.ActorId(principal))
        {
            return Results.Problem(statusCode: 403, title: "Author must match the authenticated user");
        }
        await using var transaction = await db.Database.BeginTransactionAsync();

        if (!await db.Stations.AnyAsync(station => station.Id == request.StationId) ||
            !await db.Users.AnyAsync(user => user.Id == request.InspectorId))
        {
            return Results.Problem(statusCode: 404, title: "Station or inspector not found");
        }

        var componentIds = request.Components!
            .Select(component => component!.ComponentTypeId)
            .ToList();

        var foundCount = await db.ComponentTypes.CountAsync(type => componentIds.Contains(type.Id));

        if (foundCount != componentIds.Count)
        {
            return Results.Problem(statusCode: 404, title: "Component type not found");
        }

        var inspection = new Inspection
        {
            StationId = request.StationId,
            InspectorId = request.InspectorId,
            InspectedAtUtc = request.InspectedAtUtc.GetValueOrDefault(),
            RecordedAtUtc = DateTime.UtcNow,
            Status = request.Status!.Trim(),
            Notes = request.Notes
        };

        db.Inspections.Add(inspection);
        await db.SaveChangesAsync();

        foreach (var check in request.Checks!)
        {
            db.InspectionChecks.Add(new InspectionCheck
            {
                InspectionId = inspection.Id,
                CheckType = check!.CheckType!.Trim(),
                Result = check.Result!.Trim(),
                Note = check.Note
            });
        }

        foreach (var component in request.Components!)
        {
            db.InspectionComponents.Add(new InspectionComponent
            {
                InspectionId = inspection.Id,
                ComponentTypeId = component!.ComponentTypeId,
                RequiredQuantity = component.RequiredQuantity.GetValueOrDefault(),
                ActualQuantity = component.ActualQuantity.GetValueOrDefault()
            });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Created($"/api/inspections/{inspection.Id}", inspection.ToResponse());
    }
    public static async Task<IResult> GetChecksAsync(long id, MonitoringDbContext db)
    {
        if (!await db.Inspections.AnyAsync(inspection => inspection.Id == id))
        {
            return Results.Problem(statusCode: 404, title: "Inspection not found");
        }

        var checks = await db.InspectionChecks
            .AsNoTracking()
            .Where(check => check.InspectionId == id)
            .OrderBy(check => check.CheckType)
            .Select(InspectionEvidenceMapper.CheckProjection)
            .ToListAsync();

        return Results.Ok(checks);
    }

    public static async Task<IResult> GetComponentsAsync(long id, MonitoringDbContext db)
    {
        if (!await db.Inspections.AnyAsync(inspection => inspection.Id == id))
        {
            return Results.Problem(statusCode: 404, title: "Inspection not found");
        }

        var components = await db.InspectionComponents
            .AsNoTracking()
            .Where(component => component.InspectionId == id)
            .OrderBy(component => component.ComponentTypeId)
            .Select(InspectionEvidenceMapper.ComponentProjection)
            .ToListAsync();

        return Results.Ok(components);
    }
}
