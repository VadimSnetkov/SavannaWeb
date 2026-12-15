using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Savanna.ServiceDefaults.Configuration;

namespace Savanna.ServiceDefaults.Extensions;

public static class AuthenticationExtensions
{
    /// Summary:
    /// Requires signed, unexpired tokens with the configured issuer, audience and user identity.
    public static IServiceCollection AddSavannaAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<JwtOptions>().Bind(configuration.GetRequiredSection("Jwt"))
            .Validate(o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32, "Run scripts/Start-Savanna.ps1 to configure a signing key.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience)
                && o.LifetimeMinutes is > 0 and <= 1440, "Invalid JWT settings.")
            .ValidateOnStart();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, configured) =>
        {
            var settings = configured.Value;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
                ValidateIssuer = true, ValidIssuer = settings.Issuer,
                ValidateAudience = true, ValidAudience = settings.Audience,
                ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(10), NameClaimType = "sub"
            };
        });
        services.AddAuthorizationBuilder().AddPolicy("Player", policy =>
            policy.RequireAuthenticatedUser().RequireAssertion(context =>
                Guid.TryParse(context.User.FindFirst("sub")?.Value, out var id) && id != Guid.Empty));
        return services;
    }
}
