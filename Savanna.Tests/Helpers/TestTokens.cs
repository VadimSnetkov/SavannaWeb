using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Savanna.Tests.Helpers;

public static class TestTokens
{
    public const string SigningKey = "test-only-key-not-for-deployment-01234567890123456789";
    public const string DefaultOwner = "00000000-0000-0000-0000-000000000001";

    /// Summary:
    /// Issues test credentials which still pass through the real JWT middleware.
    public static string Create(string owner = DefaultOwner, string issuer = "Savanna.Auth", string audience = "Savanna",
        string key = SigningKey, bool expired = false)
    {
        var now = DateTime.UtcNow;
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer, audience,
            [new Claim("sub", owner)], now.AddHours(-2), expired ? now.AddHours(-1) : now.AddHours(1),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)));
    }
}
