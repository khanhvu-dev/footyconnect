using FluentValidation;

namespace FootyConnect.Application.MatchRequests.Decline;

public sealed class DeclineMatchRequestCommandValidator : AbstractValidator<DeclineMatchRequestCommand>
{
    public DeclineMatchRequestCommandValidator()
    {
        RuleFor(command => command.RequestId)
            .NotEmpty();

        RuleFor(command => command.CallerUserId)
            .NotEmpty();
    }
}
