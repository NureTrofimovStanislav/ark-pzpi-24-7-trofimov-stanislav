namespace Monitoring.Api.Features.Stations;

public sealed record CreateStation(
    string? Code,
    string? Name,
    string? Location
);
