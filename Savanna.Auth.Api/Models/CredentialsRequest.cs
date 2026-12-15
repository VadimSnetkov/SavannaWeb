namespace Savanna.Auth.Api.Models;

/// Summary:
/// Carries credentials for registration or login over the API.
public sealed record CredentialsRequest(string Email, string Password);
