using FluentValidation;

namespace FootyConnect.Application.MatchRequests.Cancel;

public sealed class CancelMatchRequestCommandValidator : AbstractValidator<CancelMatchRequestCommand>
{
    public CancelMatchRequestCommandValidator()
    {
        RuleFor(command => command.RequestId)
            .NotEmpty();

        RuleFor(command => command.CallerUserId)
            .NotEmpty();
    }
}
