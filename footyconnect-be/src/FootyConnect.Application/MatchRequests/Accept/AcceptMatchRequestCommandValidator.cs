using FluentValidation;

namespace FootyConnect.Application.MatchRequests.Accept;

public sealed class AcceptMatchRequestCommandValidator : AbstractValidator<AcceptMatchRequestCommand>
{
    public AcceptMatchRequestCommandValidator()
    {
        RuleFor(command => command.RequestId)
            .NotEmpty();

        RuleFor(command => command.CallerUserId)
            .NotEmpty();
    }
}
