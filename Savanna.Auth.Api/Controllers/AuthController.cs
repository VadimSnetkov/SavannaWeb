using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Savanna.Auth.Api.Models;
using Savanna.Auth.Api.Service;

namespace Savanna.Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting("credentials")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _users;
    private readonly SignInManager<IdentityUser> _signIn;
    private readonly TokenService _tokens;
    private readonly IValidator<CredentialsRequest> _validator;

    /// Summary:
    /// Delegates password handling and lockout to ASP.NET Core Identity.
    public AuthController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn,
        TokenService tokens, IValidator<CredentialsRequest> validator)
    { _users = users; _signIn = signIn; _tokens = tokens; _validator = validator; }

    /// Summary:
    /// Registers a user with a hashed password and returns an initial access token.
    [HttpPost("register")]
    public async Task<ActionResult<TokenResponse>> Register(CredentialsRequest request)
    {
        var validation = _validator.Validate(request);
        if (!validation.IsValid) return UnprocessableEntity(new ValidationProblemDetails(validation.ToDictionary()) { Status = 422 });
        var email = request.Email.Trim();
        var user = new IdentityUser { Id = Guid.NewGuid().ToString(), UserName = email, Email = email };
        var result = await _users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return UnprocessableEntity(new ValidationProblemDetails(new Dictionary<string, string[]>
            { ["Registration"] = result.Errors.Select(e => e.Code.StartsWith("Duplicate") ? "An account with these details already exists." : e.Description).ToArray() }) { Status = 422 });
        return Ok(_tokens.Create(user));
    }

    /// Summary:
    /// Authenticates credentials and applies Identity's failed-attempt lockout.
    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(CredentialsRequest request)
    {
        var validation = _validator.Validate(request);
        if (!validation.IsValid) return UnprocessableEntity(new ValidationProblemDetails(validation.ToDictionary()) { Status = 422 });
        var user = await _users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !(await _signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Email or password is incorrect, or the account is temporarily locked." });
        return Ok(_tokens.Create(user));
    }
}
