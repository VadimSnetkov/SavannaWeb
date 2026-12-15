using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
namespace Savanna.ServiceDefaults.Extensions;

public static class SwaggerExtensions
{
    /// Summary:
    /// Adds an Authorize button for testing authenticated API calls with a bearer token.
    public static IServiceCollection AddSavannaSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] });
        });
        return services;
    }
}
