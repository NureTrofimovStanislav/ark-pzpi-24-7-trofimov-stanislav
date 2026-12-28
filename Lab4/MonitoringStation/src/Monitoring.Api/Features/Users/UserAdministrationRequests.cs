namespace Monitoring.Api.Features.Users;

public sealed record ChangeUserRole(string? Role);

public sealed record SetUserActive(bool? Active);
