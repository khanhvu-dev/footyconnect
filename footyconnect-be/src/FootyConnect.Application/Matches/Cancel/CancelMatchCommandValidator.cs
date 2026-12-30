using FluentValidation;

namespace FootyConnect.Application.Matches.Cancel;

public sealed class CancelMatchCommandValidator : AbstractValidator<CancelMatchCommand>
{
    public CancelMatchCommandValidator()
    {
        RuleFor(command => command.MatchId)
            .NotEmpty();

        RuleFor(command => command.CallerUserId)
            .NotEmpty();

        RuleFor(command => command.Reason)
            .MaximumLength(500)
            .WithMessage("Cancellation reason must be at most 500 characters.");
    }
}
