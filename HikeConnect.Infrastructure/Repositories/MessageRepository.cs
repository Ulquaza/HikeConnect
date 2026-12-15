using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class MessageRepository : IMessageRepository
    {
        private readonly HikeConnectContext _context;

        public MessageRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<Message?> AddAsync(Message message, CancellationToken ct = default)
        {
            if (message is null)
                return null;

            _context.Messages.Add(message);
            await _context.SaveChangesAsync(ct);

            return message;
        }

        public async Task<IReadOnlyList<Message>> GetThreadAsync(Guid tripId, Guid firstUserId, Guid secondUserId, CancellationToken ct = default)
        {
            return await _context.Messages
                .AsNoTracking()
                .Where(x => x.TripId == tripId &&
                    ((x.SenderId == firstUserId && x.RecipientId == secondUserId) ||
                     (x.SenderId == secondUserId && x.RecipientId == firstUserId)))
                .OrderBy(x => x.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Message>> GetUnreadForRecipientInTripAsync(Guid tripId, Guid recipientId, CancellationToken ct = default)
        {
            return await _context.Messages
                .AsNoTracking()
                .Where(x => x.TripId == tripId && x.RecipientId == recipientId && x.ReadAt == null)
                .ToListAsync(ct);
        }

        public async Task MarkThreadAsReadAsync(Guid tripId, Guid senderId, Guid recipientId, CancellationToken ct = default)
        {
            var unread = await _context.Messages
                .Where(x => x.TripId == tripId && x.SenderId == senderId && x.RecipientId == recipientId && x.ReadAt == null)
                .ToListAsync(ct);

            if (unread.Count == 0)
                return;

            var now = DateTime.UtcNow;
            foreach (var message in unread)
            {
                message.ReadAt = now;
            }

            await _context.SaveChangesAsync(ct);
        }
    }
}
