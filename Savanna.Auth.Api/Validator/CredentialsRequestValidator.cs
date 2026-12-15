using FluentValidation;
using Savanna.Auth.Api.Models;
namespace Savanna.Auth.Api.Validator;

public sealed class CredentialsRequestValidator : AbstractValidator<CredentialsRequest>
{
    /// Summary:
    /// Validates credential shape; Identity enforces registration password strength.
    public CredentialsRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}
