using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Savanna.ServiceDefaults.Extensions;

public static class ApiExtensions
{
    /// Summary:
    /// Registers shared HTTP infrastructure without sharing domain logic or databases.
    public static IServiceCollection AddSavannaService(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
        services.AddProblemDetails();
        services.AddExceptionHandler<ServiceExceptionHandler>();
        services.AddEndpointsApiExplorer();
        services.AddSavannaSwagger();
        services.AddSerilog((provider, logger) => logger.ReadFrom.Configuration(configuration).ReadFrom.Services(provider));
        services.AddSavannaAuthentication(configuration);
        return services;
    }

    /// Summary:
    /// Connects logging, exception handling, documentation and authorization in order.
    public static WebApplication UseSavannaService(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapGet("/health", () => Results.Ok(new { status = "ready" })).AllowAnonymous();
        return app;
    }
}
