using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Savanna.Auth.Api.Models;
using Savanna.Auth.Api.Persistence;
using Savanna.Auth.Api.Service;
using Savanna.Auth.Api.Validator;

namespace Savanna.Auth.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// Summary:
    /// Registers the authentication database, Identity, validation and login throttling.
    public static IServiceCollection AddSavannaIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AuthDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("AuthDatabase")));
        services.AddIdentityCore<IdentityUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        }).AddEntityFrameworkStores<AuthDbContext>().AddSignInManager();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TokenService>();
        services.AddScoped<IValidator<CredentialsRequest>, CredentialsRequestValidator>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("credentials", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = configuration.GetValue<int>("Authentication:RequestsPerMinute"), Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
        return services;
    }
}
