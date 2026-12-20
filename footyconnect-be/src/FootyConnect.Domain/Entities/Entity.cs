namespace FootyConnect.Domain.Entities;

public abstract class Entity<TKey>
{
    public TKey Id { get; set; } = default!;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
