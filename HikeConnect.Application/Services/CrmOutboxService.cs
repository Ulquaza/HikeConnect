using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace HikeConnect.Application.Services
{
    /// <summary>
    /// Доставка снимков поведенческого профиля в Twenty CRM через outbox (Р6 2.3, Р8 1.4):
    /// профиль отвечает пользователю сразу, а внешний HTTP-вызов и повторные попытки выполняет воркер.
    /// </summary>
    public class CrmOutboxService : ICrmOutboxService
    {
        private const int BatchSize = 20;
        private const int MaxAttempts = 10;
        private const int MaxErrorLength = 1024;

        private static readonly TimeSpan[] Backoff = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2), TimeSpan.FromHours(6)];

        private readonly ICrmOutboxRepository _crmOutboxRepository;
        private readonly IBehavioralProfileRepository _behavioralProfileRepository;
        private readonly IAuthService _authService;
        private readonly ICrmSyncService _crmSyncService;
        private readonly ILogger<CrmOutboxService> _logger;

        public CrmOutboxService(ICrmOutboxRepository crmOutboxRepository, IBehavioralProfileRepository behavioralProfileRepository, IAuthService authService, ICrmSyncService crmSyncService, ILogger<CrmOutboxService> logger)
        {
            _crmOutboxRepository = crmOutboxRepository;
            _behavioralProfileRepository = behavioralProfileRepository;
            _authService = authService;
            _crmSyncService = crmSyncService;
            _logger = logger;
        }

        public async Task EnqueueProfileAsync(Guid userId, Guid profileId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty || profileId == Guid.Empty)
                return;

            var now = DateTime.UtcNow;
            var message = new CrmOutboxMessage
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ProfileId = profileId,
                Status = CrmOutboxStatus.Pending,
                Attempts = 0,
                CreatedAt = now,
                NextAttemptAt = now
            };

            await _crmOutboxRepository.AddAsync(message, ct);
        }

        public async Task<int> ProcessDueAsync(CancellationToken ct = default)
        {
            var dueMessages = await _crmOutboxRepository.GetDueAsync(DateTime.UtcNow, BatchSize, ct);
            if (dueMessages.Count == 0)
                return 0;

            var processed = 0;

            foreach (var message in dueMessages)
            {
                ct.ThrowIfCancellationRequested();
                await ProcessMessageAsync(message, ct);
                processed++;
            }

            return processed;
        }

        private async Task ProcessMessageAsync(CrmOutboxMessage message, CancellationToken ct)
        {
            var now = DateTime.UtcNow;

            try
            {
                var profile = await _behavioralProfileRepository.GetByIdAsync(message.ProfileId, ct);
                if (profile is null)
                {
                    await MarkFailedAsync(message, "Behavioral profile not found.", now, ct);
                    return;
                }

                var user = await _authService.GetUserByIdAsync(message.UserId);
                if (user is null)
                {
                    await MarkFailedAsync(message, "User not found.", now, ct);
                    return;
                }

                var email = user.Email?.Trim();
                if (string.IsNullOrEmpty(email))
                {
                    await MarkFailedAsync(message, "User has no email.", now, ct);
                    return;
                }

                var fullName = string.IsNullOrWhiteSpace(user.FullName) ? user.UserName ?? string.Empty : user.FullName.Trim();

                var syncRequest = new CrmBehavioralLeadSyncRequest
                {
                    SourceUserId = message.UserId,
                    SourceProfileId = profile.Id,
                    Email = email,
                    FullName = fullName,
                    RiskTolerance = profile.RiskTolerance,
                    PacingStyle = profile.PacingStyle,
                    DisciplineLevel = profile.DisciplineLevel,
                    ConflictStrategy = profile.ConflictStrategy,
                    ProfileUpdatedAt = profile.LastUpdatedAt
                };

                var result = await _crmSyncService.SyncBehavioralProfileAsync(syncRequest, ct);
                if (result.Success)
                {
                    message.Status = CrmOutboxStatus.Processed;
                    message.ProcessedAt = now;
                    message.LastError = null;
                    await _crmOutboxRepository.UpdateAsync(message, ct);
                    return;
                }

                await HandleFailureAsync(message, result.ErrorMessage ?? "CRM sync failed.", now, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CRM outbox message {MessageId} processing threw.", message.Id);
                await HandleFailureAsync(message, ex.Message, now, ct);
            }
        }

        private async Task HandleFailureAsync(CrmOutboxMessage message, string error, DateTime now, CancellationToken ct)
        {
            message.Attempts++;
            message.LastError = Truncate(error, MaxErrorLength);

            if (message.Attempts >= MaxAttempts)
            {
                message.Status = CrmOutboxStatus.Failed;
                _logger.LogWarning("CRM outbox message {MessageId} failed after {Attempts} attempts: {Error}", message.Id, message.Attempts, message.LastError);
            }
            else
            {
                message.NextAttemptAt = now.Add(GetBackoff(message.Attempts));
                _logger.LogWarning("CRM outbox message {MessageId} attempt {Attempts} failed, retry at {NextAttemptAt}: {Error}", message.Id, message.Attempts, message.NextAttemptAt, message.LastError);
            }

            await _crmOutboxRepository.UpdateAsync(message, ct);
        }

        private async Task MarkFailedAsync(CrmOutboxMessage message, string error, DateTime now, CancellationToken ct)
        {
            message.Status = CrmOutboxStatus.Failed;
            message.LastError = Truncate(error, MaxErrorLength);
            message.ProcessedAt = null;
            message.NextAttemptAt = now;
            await _crmOutboxRepository.UpdateAsync(message, ct);
        }

        private static TimeSpan GetBackoff(int attempts)
        {
            var index = Math.Clamp(attempts - 1, 0, Backoff.Length - 1);
            return Backoff[index];
        }

        private static string Truncate(string? value, int maxLength)
        {
            var text = value?.Trim() ?? string.Empty;
            return text.Length <= maxLength ? text : text[..maxLength];
        }
    }
}
