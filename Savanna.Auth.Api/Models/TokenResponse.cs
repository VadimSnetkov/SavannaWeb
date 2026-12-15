namespace Savanna.Auth.Api.Models;

/// Summary:
/// Returns a short-lived access token and the signed-in user's email.
public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt, string Email);
