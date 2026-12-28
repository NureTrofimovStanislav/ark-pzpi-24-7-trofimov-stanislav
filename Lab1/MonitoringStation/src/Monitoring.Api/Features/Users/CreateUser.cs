namespace Monitoring.Api.Features.Users;

public sealed record CreateUser(
    string? Login,
    string? Password,
    string? Role
);
