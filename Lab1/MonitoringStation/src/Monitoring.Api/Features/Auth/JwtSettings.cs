using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using Monitoring.Data;
using System.Globalization;

namespace Monitoring.Api.Features.Auth;

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key)
{
    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var encodedKey = configuration["Jwt:SigningKey"];

        if (string.IsNullOrWhiteSpace(encodedKey))
        {
            throw new InvalidOperationException("Jwt:SigningKey must be provided as a base64 secret.");
        }

        byte[] key;

        try
        {
            key = Convert.FromBase64String(encodedKey);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be valid base64.");
        }

        if (key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
        }

        return new JwtSettings(
            configuration["Jwt:Issuer"] ?? "Monitoring.Api",
            configuration["Jwt:Audience"] ?? "Monitoring.Client",
            new SymmetricSecurityKey(key)
        );
    }

    public LoginResponse Issue(AppUser user)
    {
        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(60),
            SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(CultureInfo.InvariantCulture),
                ["av"] = user.AuthenticationVersion,
                ["role"] = user.Role,
                ["jti"] = Guid.NewGuid().ToString("N")
            }
        };

        return new LoginResponse(new JsonWebTokenHandler().CreateToken(descriptor), "Bearer", 3600);
    }
}
