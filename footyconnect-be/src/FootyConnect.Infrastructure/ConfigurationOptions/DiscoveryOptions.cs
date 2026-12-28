using FootyConnect.Application.Abstractions;

namespace FootyConnect.Infrastructure.ConfigurationOptions;

public class DiscoveryOptions : IDiscoveryFeedSettings
{
    public const string SectionName = "Discovery";

    public int CacheSeconds { get; set; } = 30;

    public int DefaultPageSize { get; set; } = 20;

    public int MaxPageSize { get; set; } = 50;
}
