using HikeConnect.Application.Services;
using HikeConnect.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HikeConnect.Application.Configurations
{
    public static class ApplicationConfiguration
    {
        public static void AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<ITokenService, JwtTokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAdminService, AdminService>();
            services.AddScoped<IMatchingService, MatchingService>();
            services.AddScoped<IBehavioralProfileService, BehavioralProfileService>();
            services.AddScoped<ICompatibilityReportService, CompatibilityReportService>();
            services.AddScoped<IParticipationRequestService, ParticipationRequestService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IChatService, ChatService>();
            services.AddScoped<ICrmOutboxService, CrmOutboxService>();
            services.AddScoped<IReminderService, ReminderService>();
            services.AddScoped<ITripService, TripService>();
        }
    }
}
