using System.Security.Claims;
namespace Savanna.ServiceDefaults.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// Summary:
    /// Reads the stable owner identifier after the Player authorization policy has passed.
    public static string PlayerId(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.FindFirst("sub")?.Value ?? throw new InvalidOperationException("Missing authenticated user.");
    }
}
