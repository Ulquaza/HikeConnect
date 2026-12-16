using HikeConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HikeConnect.Infrastructure.Configurations.EntityFramework
{
    internal class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Type)
                .HasMaxLength(64)
                .IsRequired(true);

            builder.Property(e => e.Title)
                .HasMaxLength(256)
                .IsRequired(true);

            builder.Property(e => e.Message)
                .HasMaxLength(1024)
                .IsRequired(true);

            builder.Property(e => e.Link)
                .HasMaxLength(512)
                .IsRequired(false);

            builder.Property(e => e.IsRead)
                .IsRequired(true);

            builder.Property(e => e.CreatedAt)
                .IsRequired(true);

            builder.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .IsRequired(true);

            builder.HasIndex(e => new { e.UserId, e.IsRead });
        }
    }
}
