using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace HikeConnect.Application.Services
{
    public class NotificationService : INotificationService
    {
        private const int MaxTypeLength = 64;
        private const int MaxTitleLength = 256;
        private const int MaxMessageLength = 1024;
        private const int MaxLinkLength = 512;

        /// <summary>Типы уведомлений, которые дополнительно отправляются на Email (Р2 F7 — «важные изменения»).</summary>
        private static readonly HashSet<string> EmailEnabledTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "request_created",
            "request_approved",
            "request_rejected",
            "trip_changed",
            "review_created"
        };

        private readonly INotificationRepository _notificationRepository;
        private readonly IAuthService _authService;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(INotificationRepository notificationRepository, IAuthService authService, IEmailSender emailSender, ILogger<NotificationService> logger)
        {
            _notificationRepository = notificationRepository;
            _authService = authService;
            _emailSender = emailSender;
            _logger = logger;
        }

        public async Task<NotificationDto> CreateAsync(Guid userId, string type, string title, string message, string? link = null, CancellationToken ct = default)
        {
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Type = Truncate(type, MaxTypeLength),
                Title = Truncate(title, MaxTitleLength),
                Message = Truncate(message, MaxMessageLength),
                Link = string.IsNullOrWhiteSpace(link) ? null : Truncate(link.Trim(), MaxLinkLength),
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            await _notificationRepository.AddAsync(notification, ct);

            if (EmailEnabledTypes.Contains(notification.Type))
                await TrySendEmailAsync(notification, ct);

            return MapToDto(notification);
        }

        public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(Guid userId, int take = 50, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return [];

            var notifications = await _notificationRepository.GetByUserIdAsync(userId, Math.Clamp(take, 1, 200), ct);
            return notifications.Select(MapToDto).ToList();
        }

        public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
        {
            return userId == Guid.Empty ? 0 : await _notificationRepository.GetUnreadCountAsync(userId, ct);
        }

        public Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default)
        {
            if (notificationId == Guid.Empty || userId == Guid.Empty)
                return Task.FromResult(false);

            return _notificationRepository.MarkAsReadAsync(notificationId, userId, ct);
        }

        public Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default)
        {
            return userId == Guid.Empty
                ? Task.CompletedTask
                : _notificationRepository.MarkAllAsReadAsync(userId, ct);
        }

        private async Task TrySendEmailAsync(Notification notification, CancellationToken ct)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(notification.UserId);
                var email = user?.Email?.Trim();
                if (string.IsNullOrWhiteSpace(email))
                    return;

                var body = string.IsNullOrWhiteSpace(notification.Link)
                    ? notification.Message
                    : $"{notification.Message}\n\nПодробнее: {notification.Link}";

                await _emailSender.SendAsync(email, notification.Title, body, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Ошибка SMTP не должна ломать In-app уведомление и основной сценарий.
                _logger.LogError(ex, "Email notification failed for user {UserId}, type {Type}.", notification.UserId, notification.Type);
            }
        }

        private static string Truncate(string? value, int maxLength)
        {
            var text = value?.Trim() ?? string.Empty;
            return text.Length <= maxLength ? text : text[..maxLength];
        }

        private static NotificationDto MapToDto(Notification notification)
        {
            return new NotificationDto
            {
                Id = notification.Id,
                Type = notification.Type,
                Title = notification.Title,
                Message = notification.Message,
                Link = notification.Link,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            };
        }
    }
}
