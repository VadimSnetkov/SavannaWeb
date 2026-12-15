using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Savanna.Auth.Api.Models;
using Savanna.ServiceDefaults.Configuration;

namespace Savanna.Auth.Api.Service;

public sealed class TokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;

    /// Summary:
    /// Receives configured signing settings and a testable clock.
    public TokenService(IOptions<JwtOptions> options, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(clock);
        _options = options.Value;
        _clock = clock;
    }

    /// Summary:
    /// Issues a short-lived signed token only after Identity authenticates the user.
    public TokenResponse Create(IdentityUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        var now = _clock.GetUtcNow();
        var expires = now.AddMinutes(_options.LifetimeMinutes);
        var token = new JwtSecurityToken(_options.Issuer, _options.Audience,
            [new Claim("sub", user.Id), new Claim("jti", Guid.NewGuid().ToString()),
             new Claim("iat", now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)],
            now.UtcDateTime, expires.UtcDateTime,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)), SecurityAlgorithms.HmacSha256));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires, user.Email!);
    }
}
