namespace FootyConnect.Domain.Entities;

public abstract class Entity<TKey>
{
    public TKey Id { get; set; } = default!;
    public DateTime CreatedDateTime { get; set; }
    public DateTime? UpdatedDateTime { get; set; }
}
