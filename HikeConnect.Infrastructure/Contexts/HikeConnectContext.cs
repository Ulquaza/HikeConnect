using HikeConnect.Core.Entities;
using HikeConnect.Infrastructure.Configurations.EntityFramework;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Contexts
{
    public class HikeConnectContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
    {
        public DbSet<BehavioralProfile> BehavioralProfiles { get; set; }
        public DbSet<CompatibilityReport> CompatibilityReports { get; set; }
        public DbSet<ParticipationRequest> ParticipationRequests { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<CrmOutboxMessage> CrmOutboxMessages { get; set; }
        public DbSet<Trip> Trips { get; set; }

        public HikeConnectContext(DbContextOptions<HikeConnectContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfiguration(new BehavioralProfileConfiguration());
            builder.ApplyConfiguration(new CompatibilityReportConfiguration());
            builder.ApplyConfiguration(new CrmOutboxMessageConfiguration());
            builder.ApplyConfiguration(new MessageConfiguration());
            builder.ApplyConfiguration(new NotificationConfiguration());
            builder.ApplyConfiguration(new ParticipationRequestConfiguration());
            builder.ApplyConfiguration(new ReviewConfiguration());
            builder.ApplyConfiguration(new TripConfiguration());
            builder.ApplyConfiguration(new UserConfiguration());

            builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
            builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        }
    }
}
