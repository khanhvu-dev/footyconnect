namespace FootyConnect.Application.MatchRequests.DTOs;

public sealed class MatchRequestTeamDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
