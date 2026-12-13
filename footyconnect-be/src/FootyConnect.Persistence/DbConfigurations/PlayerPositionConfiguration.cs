using FootyConnect.Domain.Entities;
using FootyConnect.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FootyConnect.Persistence.DbConfigurations
{
    public class PlayerPositionConfiguration : IEntityTypeConfiguration<PlayerPosition>
    {
        private static readonly DateTime SeedCreatedDateTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public void Configure(EntityTypeBuilder<PlayerPosition> builder)
        {
            builder.Property(pp => pp.Code)
                .IsRequired()
                .HasMaxLength(10);

            builder.Property(pp => pp.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(pp => pp.PositionGroup)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.HasIndex(pp => pp.Code)
                .IsUnique();

            builder.HasData(
                Create(1, "GK", "Goalkeeper", PositionGroup.Goalkeeper),
                Create(2, "CB", "Centre Back", PositionGroup.Defender),
                Create(3, "LB", "Left Back", PositionGroup.Defender),
                Create(4, "RB", "Right Back", PositionGroup.Defender),
                Create(5, "CDM", "Defensive Midfielder", PositionGroup.Midfielder),
                Create(6, "CM", "Central Midfielder", PositionGroup.Midfielder),
                Create(7, "CAM", "Attacking Midfielder", PositionGroup.Midfielder),
                Create(8, "LW", "Left Wing", PositionGroup.Forward),
                Create(9, "RW", "Right Wing", PositionGroup.Forward),
                Create(10, "ST", "Striker", PositionGroup.Forward));
        }

        private static PlayerPosition Create(int id, string code, string name, PositionGroup positionGroup)
        {
            return new PlayerPosition
            {
                Id = id,
                Code = code,
                Name = name,
                PositionGroup = positionGroup,
                SortOrder = id,
                CreatedDateTime = SeedCreatedDateTime
            };
        }
    }
}
