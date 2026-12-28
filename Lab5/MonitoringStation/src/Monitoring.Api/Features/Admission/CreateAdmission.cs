namespace Monitoring.Api.Features.Admission;

public sealed record CreateAdmission(long StationId, long AssessmentId, string? Decision, string? Reason);
