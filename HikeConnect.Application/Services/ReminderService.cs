using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Application.Services
{
    public class ReminderService : IReminderService
    {
        private static readonly TimeSpan SurveyGracePeriod = TimeSpan.FromHours(24);
        private static readonly TimeSpan SurveyReminderInterval = TimeSpan.FromHours(24);
        private static readonly TimeSpan ReviewReminderInterval = TimeSpan.FromHours(48);

        private const string SurveyReminderType = "survey_reminder";
        private const string ReviewReminderType = "review_reminder";

        private readonly UserManager<User> _userManager;
        private readonly IBehavioralProfileRepository _behavioralProfileRepository;
        private readonly ITripRepository _tripRepository;
        private readonly IReviewRepository _reviewRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly INotificationService _notificationService;

        public ReminderService(UserManager<User> userManager, IBehavioralProfileRepository behavioralProfileRepository, ITripRepository tripRepository, IReviewRepository reviewRepository, INotificationRepository notificationRepository, INotificationService notificationService)
        {
            _userManager = userManager;
            _behavioralProfileRepository = behavioralProfileRepository;
            _tripRepository = tripRepository;
            _reviewRepository = reviewRepository;
            _notificationRepository = notificationRepository;
            _notificationService = notificationService;
        }

        public async Task<int> ProcessRemindersAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var created = 0;

            created += await ProcessSurveyRemindersAsync(now, ct);
            created += await ProcessReviewRemindersAsync(now, ct);

            return created;
        }

        private async Task<int> ProcessSurveyRemindersAsync(DateTime now, CancellationToken ct)
        {
            var registeredBefore = now - SurveyGracePeriod;
            var userIds = await _userManager.Users
                .AsNoTracking()
                .Where(user => user.RegisteredAt <= registeredBefore)
                .Select(user => user.Id)
                .ToListAsync(ct);

            if (userIds.Count == 0)
                return 0;

            var withProfiles = (await _behavioralProfileRepository.GetUserIdsWithProfilesAsync(ct)).ToHashSet();
            var since = now - SurveyReminderInterval;
            var created = 0;

            foreach (var userId in userIds)
            {
                if (withProfiles.Contains(userId))
                    continue;

                if (await _notificationRepository.ExistsRecentAsync(userId, SurveyReminderType, since, ct))
                    continue;

                await _notificationService.CreateAsync(userId, SurveyReminderType, "Напоминание об опросе", "Пройди поведенческий опрос, чтобы подобрать совместимых напарников.", "/survey", ct);
                created++;
            }

            return created;
        }

        private async Task<int> ProcessReviewRemindersAsync(DateTime now, CancellationToken ct)
        {
            var trips = await _tripRepository.GetCompletedWithApprovedParticipantsAsync(ct);
            if (trips.Count == 0)
                return 0;

            var since = now - ReviewReminderInterval;
            var handledUsers = new HashSet<Guid>();
            var created = 0;

            foreach (var trip in trips)
            {
                foreach (var request in trip.ParticipationRequests.Where(r => r.Status == ParticipationRequestStatus.Approved))
                {
                    if (request.UserId == trip.AuthorId || handledUsers.Contains(request.UserId))
                        continue;

                    if (await _reviewRepository.ExistsForAuthorAndTripAsync(request.UserId, trip.Id, ct))
                        continue;

                    handledUsers.Add(request.UserId);

                    if (await _notificationRepository.ExistsRecentAsync(request.UserId, ReviewReminderType, since, ct))
                        continue;

                    await _notificationService.CreateAsync(request.UserId, ReviewReminderType, "Напоминание об отзыве", $"Оставь отзыв об организаторе похода «{trip.Name}».", $"/trip/{trip.Id}", ct);
                    created++;
                }
            }

            return created;
        }
    }
}
