using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Savanna.Auth.Api.Persistence;

public sealed class AuthDbContext : IdentityDbContext<IdentityUser>
{
    /// Summary:
    /// Connects Identity's user and password-hash storage to the authentication database.
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }
}
