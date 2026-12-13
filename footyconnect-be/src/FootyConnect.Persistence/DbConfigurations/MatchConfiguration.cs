using FootyConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FootyConnect.Persistence.DbConfigurations
{
    public class MatchConfiguration : IEntityTypeConfiguration<Match>
    {
        public void Configure(EntityTypeBuilder<Match> builder)
        {
            builder.Property(m => m.MatchFormat)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(m => m.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(m => m.CancellationReason)
                .HasMaxLength(500);

            builder.Property(m => m.RowVersion)
                .IsRowVersion();

            builder.HasIndex(m => m.MatchRequestId)
                .IsUnique();

            builder.HasOne(m => m.MatchRequest)
                .WithOne(mr => mr.Match)
                .HasForeignKey<Match>(m => m.MatchRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.TeamA)
                .WithMany(t => t.MatchesAsTeamA)
                .HasForeignKey(m => m.TeamAId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.TeamB)
                .WithMany(t => t.MatchesAsTeamB)
                .HasForeignKey(m => m.TeamBId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(m => new { m.TeamAId, m.StartUtc, m.EndUtc });
            builder.HasIndex(m => new { m.TeamBId, m.StartUtc, m.EndUtc });

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Matches_ValidWindow", "[EndUtc] > [StartUtc]");
                t.HasCheckConstraint("CK_Matches_DifferentTeams", "[TeamAId] <> [TeamBId]");
            });
        }
    }
}
