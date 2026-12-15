using Microsoft.EntityFrameworkCore;
using Savanna.Auth.Api.Extensions;
using Savanna.Auth.Api.Persistence;
using Savanna.ServiceDefaults.Extensions;

namespace Savanna.Auth.Api;

public partial class Program
{
    /// Summary:
    /// Starts authentication and applies committed database migrations when configured.
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables();
        builder.Services.AddSavannaService(builder.Configuration);
        builder.Services.AddSavannaIdentity(builder.Configuration);
        var app = builder.Build();
        if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
        }
        app.UseSavannaService();
        app.UseRateLimiter();
        await app.RunAsync();
    }
}
