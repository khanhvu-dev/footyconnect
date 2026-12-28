using FootyConnect.Application.Common.Links;
using FootyConnect.Domain.Repositories;

namespace FootyConnect.Application.Discovery.DTOs;

public static class DiscoveryTeamDtoMappingConfiguration
{
    public static IReadOnlyList<DiscoveryTeamDto> ToDtos(this IEnumerable<DiscoveryTeamRow> rows)
    {
        return rows.Select(row => row.ToDto()).ToList();
    }

    public static DiscoveryTeamDto ToDto(this DiscoveryTeamRow row)
    {
        return new DiscoveryTeamDto
        {
            Id = row.Id,
            Name = row.Name,
            ManagerName = row.ManagerName,
            MatchFormat = row.MatchFormat,
            SkillLevel = row.SkillLevel,
            MemberCount = row.MemberCount,
            IsBusy = row.IsBusy
        };
    }

    public static DiscoveryTeamDto WithLinks(
        this DiscoveryTeamDto dto,
        IReadOnlyDictionary<string, LinkDto> links)
    {
        return new DiscoveryTeamDto
        {
            Id = dto.Id,
            Name = dto.Name,
            ManagerName = dto.ManagerName,
            MatchFormat = dto.MatchFormat,
            SkillLevel = dto.SkillLevel,
            MemberCount = dto.MemberCount,
            IsBusy = dto.IsBusy,
            Links = links
        };
    }
}
