using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class NotificationRepository : INotificationRepository
    {
        private readonly HikeConnectContext _context;

        public NotificationRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<Notification?> AddAsync(Notification notification, CancellationToken ct = default)
        {
            if (notification is null)
                return null;

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync(ct);

            return notification;
        }

        public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(Guid userId, int take, CancellationToken ct = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .Take(take)
                .ToListAsync(ct);
        }

        public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .CountAsync(x => x.UserId == userId && !x.IsRead, ct);
        }

        public async Task<bool> ExistsRecentAsync(Guid userId, string type, DateTime sinceUtc, CancellationToken ct = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .AnyAsync(x => x.UserId == userId && x.Type == type && x.CreatedAt >= sinceUtc, ct);
        }

        public async Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default)
        {
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(x => x.Id == notificationId && x.UserId == userId, ct);

            if (notification is null)
                return false;
            if (notification.IsRead)
                return true;

            notification.IsRead = true;
            await _context.SaveChangesAsync(ct);
            return true;
        }

        public async Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default)
        {
            var unread = await _context.Notifications
                .Where(x => x.UserId == userId && !x.IsRead)
                .ToListAsync(ct);

            if (unread.Count == 0)
                return;

            foreach (var notification in unread)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync(ct);
        }
    }
}
