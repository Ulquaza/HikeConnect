using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace HikeConnect.Application.Services
{
    public class BehavioralProfileService : IBehavioralProfileService
    {
        private readonly IBehavioralProfileRepository _behavioralProfileRepository;
        private readonly IMatchingService _matchingService;
        private readonly ICrmOutboxService _crmOutboxService;
        private readonly ILogger<BehavioralProfileService> _logger;

        public BehavioralProfileService(IBehavioralProfileRepository behavioralProfileRepository, IMatchingService matchingService, ICrmOutboxService crmOutboxService, ILogger<BehavioralProfileService> logger)
        {
            _behavioralProfileRepository = behavioralProfileRepository;
            _matchingService = matchingService;
            _crmOutboxService = crmOutboxService;
            _logger = logger;
        }

        public async Task<BehavioralProfileDto?> CreateAsync(BehavioralSurveySubmissionRequest request, Guid userId, CancellationToken cancellationToken = default)
        {
            if (request is null || userId == Guid.Empty)
                return null;
            request.UserId = userId;

            // Каждый завершённый опрос — новая запись, предыдущие остаются в истории (Р6 2.3, Р8 3.1).
            var normalizedProfile = _matchingService.BuildBehavioralProfile(request);
            var saved = await _behavioralProfileRepository.AddAsync(normalizedProfile, cancellationToken);

            if (saved is not null)
                await TryEnqueueCrmSyncAsync(saved, userId, cancellationToken).ConfigureAwait(false);

            return MapToDto(saved);
        }

        public async Task<IReadOnlyList<BehavioralProfileDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty)
                return [];

            var profiles = await _behavioralProfileRepository.GetHistoryByUserIdAsync(userId, cancellationToken);
            return profiles
                .Select(MapToDto)
                .Where(dto => dto is not null)
                .Cast<BehavioralProfileDto>()
                .ToList();
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
                return;

            await _behavioralProfileRepository.DeleteAsync(id, cancellationToken);
        }

        public async Task<IReadOnlyList<BehavioralProfileDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var profiles = await _behavioralProfileRepository.GetAllAsync(cancellationToken);
            return profiles.Select(MapToDto).Where(dto => dto is not null).Cast<BehavioralProfileDto>().ToList();
        }

        public async Task<BehavioralProfileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
                return null;

            var profile = await _behavioralProfileRepository.GetByIdAsync(id, cancellationToken);
            return MapToDto(profile);
        }

        public async Task<BehavioralProfileDto?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty)
                return null;

            var profile = await _behavioralProfileRepository.GetByUserIdAsync(userId, cancellationToken);
            return MapToDto(profile);
        }

        /// <summary>
        /// Снимок профиля уходит в Twenty асинхронно через outbox (Р6 сообщение 12):
        /// запрос не ждёт внешнюю систему, доставка и повторы выполняются фоновым воркером.
        /// </summary>
        private async Task TryEnqueueCrmSyncAsync(BehavioralProfile profile, Guid userId, CancellationToken cancellationToken)
        {
            try
            {
                await _crmOutboxService.EnqueueProfileAsync(userId, profile.Id, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue CRM sync for behavioral profile (user {UserId}).", userId);
            }
        }

        private static BehavioralProfileDto? MapToDto(BehavioralProfile? profile)
        {
            if (profile is null)
                return null;

            return new BehavioralProfileDto
            {
                Id = profile.Id,
                UserId = profile.UserId,
                RiskTolerance = profile.RiskTolerance,
                PacingStyle = profile.PacingStyle,
                DisciplineLevel = profile.DisciplineLevel,
                ConflictStrategy = profile.ConflictStrategy,
                LastUpdatedAt = profile.LastUpdatedAt
            };
        }
    }
}
