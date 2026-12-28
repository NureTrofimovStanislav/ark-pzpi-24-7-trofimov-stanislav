namespace Monitoring.Api.Features.Stations;

public sealed record StationResponse(
    long Id,
    string Code,
    string Name,
    string? Location,
    DateTime CreatedAtUtc,
    DateTime? RetiredAtUtc
);
