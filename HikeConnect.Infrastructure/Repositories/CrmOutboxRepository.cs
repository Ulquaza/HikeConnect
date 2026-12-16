using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class CrmOutboxRepository : ICrmOutboxRepository
    {
        private readonly HikeConnectContext _context;

        public CrmOutboxRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<CrmOutboxMessage?> AddAsync(CrmOutboxMessage message, CancellationToken ct = default)
        {
            if (message is null)
                return null;

            _context.CrmOutboxMessages.Add(message);
            await _context.SaveChangesAsync(ct);

            return message;
        }

        public async Task<IReadOnlyList<CrmOutboxMessage>> GetDueAsync(DateTime nowUtc, int take, CancellationToken ct = default)
        {
            return await _context.CrmOutboxMessages
                .Where(x => x.Status == CrmOutboxStatus.Pending && x.NextAttemptAt <= nowUtc)
                .OrderBy(x => x.CreatedAt)
                .Take(take)
                .ToListAsync(ct);
        }

        public async Task<CrmOutboxMessage?> UpdateAsync(CrmOutboxMessage message, CancellationToken ct = default)
        {
            if (message is null)
                return null;

            _context.Entry(message).State = EntityState.Modified;
            await _context.SaveChangesAsync(ct);

            return message;
        }
    }
}
