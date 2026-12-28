namespace Monitoring.Api.Features.Devices;

public sealed record DeviceResponse(
    long Id,
    string Code,
    string Model,
    DateTime CreatedAtUtc,
    DateTime? RetiredAtUtc
);
