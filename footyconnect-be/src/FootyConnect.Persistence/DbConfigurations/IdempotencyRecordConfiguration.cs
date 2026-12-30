using FootyConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FootyConnect.Persistence.DbConfigurations
{
    public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
    {
        public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
        {
            builder.Property(record => record.Key)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(record => record.Method)
                .IsRequired()
                .HasMaxLength(10);

            builder.Property(record => record.Path)
                .IsRequired()
                .HasMaxLength(2048);

            builder.Property(record => record.RequestHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(record => record.ContentType)
                .HasMaxLength(256);

            builder.Property(record => record.ResponseBody)
                .IsRequired();

            builder.HasIndex(record => new { record.UserId, record.Key })
                .IsUnique();

            builder.HasIndex(record => record.ExpiresAtUtc);
        }
    }
}
