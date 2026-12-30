using FluentValidation;
using FootyConnect.Application.Abstractions.Commands;
using FootyConnect.Application.Abstractions.Queries;
using FootyConnect.Application.Common;
using FootyConnect.Application.Common.Links;
using FootyConnect.Application.Common.Results;
using FootyConnect.Application.Discovery.DTOs;
using FootyConnect.Application.Discovery.GetDiscoveryFeed;
using FootyConnect.Application.MatchRequests;
using Microsoft.Extensions.DependencyInjection;

namespace FootyConnect.Application;

public static class ApplicationServicesExtensions
{
    public static IServiceCollection AddHandlers(this IServiceCollection services)
    {
        services.AddScoped<Dispatcher>();
        services.AddSingleton<IResourceLinkBuilder, ResourceLinkBuilder>();
        services.AddSingleton<IMatchRequestFactory, MatchRequestFactory>();

        services.Scan(scan => scan.FromAssemblies(typeof(IQueryHandler<,>).Assembly)
            .AddClasses(classes => classes
                .AssignableTo(typeof(IQueryHandler<,>))
                .Where(type => type != typeof(CachedDiscoveryFeedQueryHandler)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IValidator<>)))
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        services.Decorate<IQueryHandler<GetDiscoveryFeedQuery, PagedResult<DiscoveryTeamDto>>,
            CachedDiscoveryFeedQueryHandler>();

        return services;
    }
}
