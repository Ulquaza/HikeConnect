using HikeConnect.Core.Dtos;

namespace HikeConnect.Core.Interfaces
{
    public interface INotificationService
    {
        Task<NotificationDto> CreateAsync(Guid userId, string type, string title, string message, string? link = null, CancellationToken ct = default);
        Task<IReadOnlyList<NotificationDto>> GetForUserAsync(Guid userId, int take = 50, CancellationToken ct = default);
        Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
        Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default);
        Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);
    }
}
