using FootyConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FootyConnect.Persistence.DbConfigurations
{
    public class MatchRequestConfiguration : IEntityTypeConfiguration<MatchRequest>
    {
        public void Configure(EntityTypeBuilder<MatchRequest> builder)
        {
            builder.Property(mr => mr.MatchFormat)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(mr => mr.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(mr => mr.Message)
                .HasMaxLength(500);

            builder.Property(mr => mr.RowVersion)
                .IsRowVersion();

            builder.HasOne(mr => mr.RequestingTeam)
                .WithMany(t => t.OutgoingMatchRequests)
                .HasForeignKey(mr => mr.RequestingTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(mr => mr.OpponentTeam)
                .WithMany(t => t.IncomingMatchRequests)
                .HasForeignKey(mr => mr.OpponentTeamId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(mr => new { mr.RequestingTeamId, mr.ProposedStartUtc, mr.ProposedEndUtc });
            builder.HasIndex(mr => new { mr.OpponentTeamId, mr.ProposedStartUtc, mr.ProposedEndUtc });

            builder.HasIndex(mr => new { mr.RequestingTeamId, mr.OpponentTeamId, mr.ProposedStartUtc })
                .IsUnique()
                .HasFilter("[Status] = 'Pending'");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_MatchRequests_ValidWindow", "[ProposedEndUtc] > [ProposedStartUtc]");
                t.HasCheckConstraint("CK_MatchRequests_DifferentTeams", "[RequestingTeamId] <> [OpponentTeamId]");
            });
        }
    }
}
