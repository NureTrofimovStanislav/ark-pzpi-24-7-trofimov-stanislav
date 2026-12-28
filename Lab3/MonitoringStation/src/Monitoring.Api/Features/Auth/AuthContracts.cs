namespace Monitoring.Api.Features.Auth;

public sealed record LoginRequest(string? Login, string? Password);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public sealed record LoginResponse(string AccessToken, string TokenType, int ExpiresIn);

