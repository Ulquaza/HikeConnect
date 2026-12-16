using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface INotificationRepository
    {
        Task<Notification?> AddAsync(Notification notification, CancellationToken ct = default);
        Task<IReadOnlyList<Notification>> GetByUserIdAsync(Guid userId, int take, CancellationToken ct = default);
        Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
        Task<bool> ExistsRecentAsync(Guid userId, string type, DateTime sinceUtc, CancellationToken ct = default);
        Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default);
        Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);
    }
}
