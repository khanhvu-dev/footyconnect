using FluentValidation;
using FootyConnect.Application.Abstractions;
using FootyConnect.CrossCuttingConcerns.DateTimes;

namespace FootyConnect.Application.MatchRequests.Create;

public sealed class CreateMatchRequestCommandValidator : AbstractValidator<CreateMatchRequestCommand>
{
    public CreateMatchRequestCommandValidator(
        IMatchRequestSettings settings,
        IDateTimeProvider dateTimeProvider)
    {
        RuleFor(command => command.CallerUserId)
            .NotEmpty();

        RuleFor(command => command.RequestingTeamId)
            .NotEmpty();

        RuleFor(command => command.OpponentTeamId)
            .NotEmpty();

        RuleFor(command => command)
            .Must(command => command.RequestingTeamId != command.OpponentTeamId)
            .WithMessage("The requesting team and opponent team must be different.");

        RuleFor(command => command.MatchFormat)
            .IsInEnum()
            .WithMessage("The match format is not valid.");

        RuleFor(command => command.Message)
            .MaximumLength(500)
            .WithMessage("Message must be at most 500 characters.");

        RuleFor(command => command.ProposedEndUtc)
            .GreaterThan(command => command.ProposedStartUtc)
            .WithMessage("The proposed window must end after it starts.");

        RuleFor(command => command.ProposedStartUtc)
            .Must(startUtc => startUtc > dateTimeProvider.UtcNow)
            .WithMessage("The proposed window must be in the future.");

        RuleFor(command => command.ProposedStartUtc)
            .Must(startUtc => startUtc > dateTimeProvider.UtcNow.AddHours(settings.ExpiryLeadHours))
            .WithMessage($"The proposed start must be more than {settings.ExpiryLeadHours} hours away.");

        RuleFor(command => command)
            .Must(command =>
                MatchRequestExpiry.CalculateExpiresAtUtc(
                    dateTimeProvider.UtcNow,
                    command.ProposedStartUtc,
                    settings) > dateTimeProvider.UtcNow)
            .WithMessage("The request expiry must be in the future.");
    }
}
