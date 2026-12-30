using FluentValidation;

namespace FootyConnect.Application.MatchRequests.Get;

public sealed class GetMatchRequestQueryValidator : AbstractValidator<GetMatchRequestQuery>
{
    public GetMatchRequestQueryValidator()
    {
        RuleFor(query => query.RequestId)
            .NotEmpty();

        RuleFor(query => query.CallerUserId)
            .NotEmpty();
    }
}
