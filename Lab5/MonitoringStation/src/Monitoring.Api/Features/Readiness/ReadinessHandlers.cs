using Microsoft.EntityFrameworkCore;
using Monitoring.Data;

namespace Monitoring.Api.Features.Readiness;

public static class ReadinessHandlers
{
    public static async Task<IResult> GetAllAsync(MonitoringDbContext db)
    {
        var items = await db.Assessments
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(ReadinessMapper.Projection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetByIdAsync(long id, MonitoringDbContext db)
    {
        var item = await db.Assessments
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(ReadinessMapper.Projection)
            .SingleOrDefaultAsync();

        if (item is null)
        {
            return Results.Problem(statusCode: 404, title: "Readiness not found");
        }

        return Results.Ok(item);
    }

    public static async Task<IResult> GetReasonsAsync(long id, MonitoringDbContext db)
    {
        var assessment = await db.Assessments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (assessment is null)
        {
            return Results.Problem(statusCode: 404, title: "Assessment not found");
        }

        var items = await db.AssessmentReasons
            .AsNoTracking()
            .Where(item => item.AssessmentId == id)
            .OrderBy(item => item.ReasonCode)
            .Select(AssessmentEvidenceMapper.ReasonsProjection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetComponentsAsync(long id, MonitoringDbContext db)
    {
        var assessment = await db.Assessments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (assessment is null)
        {
            return Results.Problem(statusCode: 404, title: "Assessment not found");
        }

        var items = await db.AssessmentComponents
            .AsNoTracking()
            .Where(item => item.AssessmentId == id)
            .OrderBy(item => item.ComponentTypeId)
            .Select(AssessmentEvidenceMapper.ComponentsProjection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetTelemetryAsync(long id, MonitoringDbContext db)
    {
        var assessment = await db.Assessments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (assessment is null)
        {
            return Results.Problem(statusCode: 404, title: "Assessment not found");
        }

        var hasMismatch = await db.AssessmentTelemetry
            .Where(evidence => evidence.AssessmentId == id)
            .Join(db.Telemetry, evidence => evidence.TelemetryId, telemetry => telemetry.Id,
                (evidence, telemetry) => telemetry.AssignmentId)
            .Join(db.Assignments, assignmentId => assignmentId, assignment => assignment.Id,
                (assignmentId, assignment) => assignment.StationId)
            .AnyAsync(stationId => stationId != assessment.StationId);

        if (hasMismatch)
        {
            return Results.Problem(statusCode: 409, title: "Telemetry evidence belongs to another station");
        }

        var items = await db.AssessmentTelemetry
            .AsNoTracking()
            .Where(item => item.AssessmentId == id)
            .OrderBy(item => item.TelemetryId)
            .Select(AssessmentEvidenceMapper.TelemetryProjection)
            .ToListAsync();

        return Results.Ok(items);
    }

    public static async Task<IResult> GetDefectsAsync(long id, MonitoringDbContext db)
    {
        var assessment = await db.Assessments
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (assessment is null)
        {
            return Results.Problem(statusCode: 404, title: "Assessment not found");
        }

        var hasMismatch = await db.AssessmentDefects
            .Where(evidence => evidence.AssessmentId == id)
            .Join(db.Defects, evidence => evidence.DefectId, defect => defect.Id,
                (evidence, defect) => defect.StationId)
            .AnyAsync(stationId => stationId != assessment.StationId);

        if (hasMismatch)
        {
            return Results.Problem(statusCode: 409, title: "Defect evidence belongs to another station");
        }

        var items = await db.AssessmentDefects
            .AsNoTracking()
            .Where(item => item.AssessmentId == id)
            .OrderBy(item => item.DefectId)
            .Select(AssessmentEvidenceMapper.DefectsProjection)
            .ToListAsync();

        return Results.Ok(items);
    }

}
