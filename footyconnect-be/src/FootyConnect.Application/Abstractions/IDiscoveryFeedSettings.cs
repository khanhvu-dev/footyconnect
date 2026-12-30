namespace FootyConnect.Application.Abstractions;

public interface IDiscoveryFeedSettings
{
    int DefaultPageSize { get; }

    int MaxPageSize { get; }
}
