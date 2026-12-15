namespace Savanna.ServiceDefaults.Configuration;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "Savanna.Auth";
    public string Audience { get; set; } = "Savanna";
    public string SigningKey { get; set; } = "";
    public int LifetimeMinutes { get; set; } = 60;
}
