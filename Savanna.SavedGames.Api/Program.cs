using Microsoft.EntityFrameworkCore;
using Savanna.SavedGames.Api.Extensions;
using Savanna.SavedGames.Api.Persistence;
using Savanna.ServiceDefaults.Extensions;
namespace Savanna.SavedGames.Api;

public partial class Program
{
    /// Summary:
    /// Starts saved games and applies committed database migrations when configured.
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables();
        builder.Services.AddSavannaService(builder.Configuration);
        builder.Services.AddSavedGames(builder.Configuration);
        var app = builder.Build();
        if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SavedGamesDbContext>().Database.MigrateAsync();
        }
        app.UseSavannaService();
        await app.RunAsync();
    }
}
