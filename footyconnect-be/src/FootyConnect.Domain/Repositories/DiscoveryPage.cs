namespace FootyConnect.Domain.Repositories;

public sealed record DiscoveryPage(IReadOnlyList<DiscoveryTeamRow> Items, int Total);
