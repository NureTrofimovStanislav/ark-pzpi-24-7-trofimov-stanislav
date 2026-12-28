namespace Monitoring.Api.Features.ComponentTypes;

public sealed record ComponentTypeResponse(
    long Id,
    string Code,
    string Name,
    bool Active
);
