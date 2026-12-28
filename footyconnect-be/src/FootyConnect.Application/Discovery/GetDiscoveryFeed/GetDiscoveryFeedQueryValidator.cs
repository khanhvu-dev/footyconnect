using FluentValidation;
using FootyConnect.Application.Abstractions;

namespace FootyConnect.Application.Discovery.GetDiscoveryFeed;

public class GetDiscoveryFeedQueryValidator : AbstractValidator<GetDiscoveryFeedQuery>
{
    public GetDiscoveryFeedQueryValidator(IDiscoveryFeedSettings settings)
    {
        RuleFor(query => query)
            .Must(query => query.BusyFromUtc.HasValue == query.BusyToUtc.HasValue)
            .WithMessage("busyFromUtc and busyToUtc must be provided together.");

        RuleFor(query => query)
            .Must(query =>
                !query.BusyFromUtc.HasValue
                || !query.BusyToUtc.HasValue
                || query.BusyToUtc.Value > query.BusyFromUtc.Value)
            .WithMessage("busyToUtc must be after busyFromUtc.");

        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1)
            .When(query => query.Page.HasValue)
            .WithMessage("page must be at least 1.");

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, settings.MaxPageSize)
            .When(query => query.PageSize.HasValue)
            .WithMessage($"pageSize must be between 1 and {settings.MaxPageSize}.");
    }
}
