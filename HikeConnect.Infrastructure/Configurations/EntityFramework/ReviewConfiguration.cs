using HikeConnect.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HikeConnect.Infrastructure.Configurations.EntityFramework
{
    internal class ReviewConfiguration : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Emotion)
                .IsRequired(true);

            builder.Property(e => e.AdequacyRating)
                .IsRequired(true);

            builder.Property(e => e.StressResistance)
                .IsRequired(true);

            builder.Property(e => e.Comment)
                .HasMaxLength(1024)
                .IsRequired(false);

            builder.Property(e => e.CreatedAt)
                .IsRequired(true);

            builder.HasOne(e => e.Trip)
                .WithMany()
                .HasForeignKey(e => e.TripId)
                .IsRequired(true);

            builder.HasOne(e => e.Author)
                .WithMany()
                .HasForeignKey(e => e.AuthorId)
                .IsRequired(true);

            builder.HasOne(e => e.Target)
                .WithMany()
                .HasForeignKey(e => e.TargetId)
                .IsRequired(true);

            // Один отзыв об инициаторе похода от участника (Р4 4.4).
            builder.HasIndex(e => new { e.AuthorId, e.TripId })
                .IsUnique();

            builder.HasIndex(e => e.TargetId);
        }
    }
}
