using FluentValidation;
using Savanna.Contracts;
namespace Savanna.SavedGames.Api.Validator;

public sealed class SaveGameRequestValidator : AbstractValidator<SaveGameRequest>
{
    /// Summary:
    /// Requires a session identifier and a short, meaningful save name.
    public SaveGameRequestValidator()
    {
        RuleFor(x => x.GameId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
    }
}
