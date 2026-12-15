using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Savanna.Contracts;
using Savanna.SavedGames.Api.Persistence;
using Savanna.SavedGames.Api.Service;
using Savanna.SavedGames.Api.Validator;
namespace Savanna.SavedGames.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// Summary:
    /// Registers saved-game persistence and an HTTP connection to simulation.
    public static IServiceCollection AddSavedGames(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<SavedGamesDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("SavedGamesDatabase")));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<SavedGameService>();
        services.AddScoped<IValidator<SaveGameRequest>, SaveGameRequestValidator>();
        services.AddHttpClient<SimulationClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Services:SimulationUrl"] ?? throw new InvalidOperationException("Missing simulation URL."));
            client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int>("Services:TimeoutSeconds"));
        });
        return services;
    }
}
