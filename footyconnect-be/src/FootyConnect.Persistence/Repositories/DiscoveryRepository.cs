using FootyConnect.Domain.Enums;
using FootyConnect.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FootyConnect.Persistence.Repositories;

public sealed class DiscoveryRepository(FootyConnectDbContext dbContext) : IDiscoveryRepository
{
    public async Task<DiscoveryPage> GetTeamsAsync(
        DiscoveryFilter filter,
        CancellationToken cancellationToken = default)
    {
        DateTime? busyFromUtc = filter.BusyFromUtc;
        DateTime? busyToUtc = filter.BusyToUtc;
        Guid callerUserId = filter.CallerUserId;
        Guid? teamId = filter.TeamId;
        string? namePattern = string.IsNullOrEmpty(filter.Name)
            ? null
            : $"%{EscapeLikePattern(filter.Name)}%";
        string? skillLevel = filter.SkillLevel?.ToString();
        string? matchFormat = filter.MatchFormat?.ToString();
        int offset = (filter.Page - 1) * filter.PageSize;
        int pageSize = filter.PageSize;

        FormattableString sql = $"""
            SELECT
                [t].[Id],
                [t].[Name],
                [u].[Name] AS [ManagerName],
                [t].[MatchFormat],
                [t].[SkillLevel],
                (
                    SELECT COUNT(*)
                    FROM [TeamMembers] AS [tm]
                    WHERE [tm].[TeamId] = [t].[Id] AND [tm].[IsActive] = 1
                ) AS [MemberCount],
                CASE
                    WHEN {busyFromUtc} IS NOT NULL AND {busyToUtc} IS NOT NULL THEN
                        CAST(CASE WHEN EXISTS (
                            SELECT 1
                            FROM [Matches] AS [m]
                            WHERE ([m].[TeamAId] = [t].[Id] OR [m].[TeamBId] = [t].[Id])
                              AND [m].[Status] IN (N'Scheduled', N'Confirmed')
                              AND [m].[StartUtc] < {busyToUtc}
                              AND [m].[EndUtc] > {busyFromUtc}
                        ) THEN 1 ELSE 0 END AS bit)
                    ELSE CAST(NULL AS bit)
                END AS [IsBusy],
                COUNT(*) OVER() AS [TotalCount]
            FROM [Teams] AS [t]
            INNER JOIN [Users] AS [u] ON [t].[ManagerId] = [u].[Id]
            WHERE (
                    ({teamId} IS NULL AND [t].[ManagerId] <> {callerUserId})
                    OR ({teamId} IS NOT NULL AND [t].[Id] <> {teamId})
                  )
              AND ({namePattern} IS NULL OR LOWER([t].[Name]) LIKE LOWER({namePattern}) ESCAPE N'\')
              AND ({skillLevel} IS NULL OR [t].[SkillLevel] = {skillLevel})
              AND ({matchFormat} IS NULL OR [t].[MatchFormat] = {matchFormat})
            ORDER BY [t].[Name], [t].[Id]
            OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY
            """;

        List<DiscoverySqlRow> rows = await dbContext.Database
            .SqlQuery<DiscoverySqlRow>(sql)
            .ToListAsync(cancellationToken);

        int total = rows.Count == 0 ? 0 : rows[0].TotalCount;
        IReadOnlyList<DiscoveryTeamRow> items = rows
            .Select(row => new DiscoveryTeamRow(
                row.Id,
                row.Name,
                row.ManagerName,
                Enum.Parse<MatchFormat>(row.MatchFormat),
                Enum.Parse<SkillLevel>(row.SkillLevel),
                row.MemberCount,
                row.IsBusy))
            .ToList();

        return new DiscoveryPage(items, total);
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");
    }
}

public sealed class DiscoverySqlRow
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ManagerName { get; set; }

    public string MatchFormat { get; set; } = string.Empty;

    public string SkillLevel { get; set; } = string.Empty;

    public int MemberCount { get; set; }

    public bool? IsBusy { get; set; }

    public int TotalCount { get; set; }
}
