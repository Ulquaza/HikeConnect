using HikeConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HikeConnect.Infrastructure.Configurations.EntityFramework
{
    internal class CrmOutboxMessageConfiguration : IEntityTypeConfiguration<CrmOutboxMessage>
    {
        public void Configure(EntityTypeBuilder<CrmOutboxMessage> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Status)
                .IsRequired(true);

            builder.Property(e => e.Attempts)
                .IsRequired(true);

            builder.Property(e => e.CreatedAt)
                .IsRequired(true);

            builder.Property(e => e.NextAttemptAt)
                .IsRequired(true);

            builder.Property(e => e.ProcessedAt)
                .IsRequired(false);

            builder.Property(e => e.LastError)
                .HasMaxLength(1024)
                .IsRequired(false);

            builder.HasIndex(e => new { e.Status, e.NextAttemptAt });
        }
    }
}
