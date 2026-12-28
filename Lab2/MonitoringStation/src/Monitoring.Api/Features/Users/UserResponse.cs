namespace Monitoring.Api.Features.Users;

public sealed record UserResponse(
    long Id,
    string Login,
    string Role,
    bool Active,
    DateTime CreatedAtUtc
);
