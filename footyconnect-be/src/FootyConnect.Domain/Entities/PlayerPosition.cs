using FootyConnect.Domain.Enums;

namespace FootyConnect.Domain.Entities;

public class PlayerPosition : Entity<int>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public PositionGroup PositionGroup { get; set; }
    public int SortOrder { get; set; }
}
