using HikeConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HikeConnect.Infrastructure.Configurations.EntityFramework
{
    internal class MessageConfiguration : IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Text)
                .HasMaxLength(2048)
                .IsRequired(true);

            builder.Property(e => e.CreatedAt)
                .IsRequired(true);

            builder.Property(e => e.ReadAt)
                .IsRequired(false);

            builder.HasOne(e => e.Trip)
                .WithMany()
                .HasForeignKey(e => e.TripId)
                .IsRequired(true);

            builder.HasOne(e => e.Sender)
                .WithMany()
                .HasForeignKey(e => e.SenderId)
                .IsRequired(true);

            builder.HasOne(e => e.Recipient)
                .WithMany()
                .HasForeignKey(e => e.RecipientId)
                .IsRequired(true);

            builder.HasIndex(e => new { e.TripId, e.CreatedAt });
            builder.HasIndex(e => new { e.RecipientId, e.ReadAt });
        }
    }
}
