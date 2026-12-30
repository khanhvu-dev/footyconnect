using FluentValidation;

namespace FootyConnect.Application.Matches.Get;

public sealed class GetMatchQueryValidator : AbstractValidator<GetMatchQuery>
{
    public GetMatchQueryValidator()
    {
        RuleFor(query => query.MatchId)
            .NotEmpty();

        RuleFor(query => query.CallerUserId)
            .NotEmpty();
    }
}
