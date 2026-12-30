using FluentValidation;

namespace FootyConnect.Application.MatchRequests.List;

public sealed class GetMatchRequestsQueryValidator : AbstractValidator<GetMatchRequestsQuery>
{
    public GetMatchRequestsQueryValidator()
    {
        RuleFor(query => query.CallerUserId)
            .NotEmpty();

        RuleFor(query => query.Direction)
            .IsInEnum()
            .When(query => query.Direction.HasValue)
            .WithMessage("The direction filter is not valid.");

        RuleFor(query => query.Status)
            .IsInEnum()
            .When(query => query.Status.HasValue)
            .WithMessage("The status filter is not valid.");

        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1)
            .When(query => query.Page.HasValue)
            .WithMessage("page must be at least 1.");

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, MatchRequestPaging.MaxPageSize)
            .When(query => query.PageSize.HasValue)
            .WithMessage($"pageSize must be between 1 and {MatchRequestPaging.MaxPageSize}.");
    }
}
