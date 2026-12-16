using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class BehavioralProfileRepository : IBehavioralProfileRepository
    {
        private readonly HikeConnectContext _context;

        public BehavioralProfileRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<BehavioralProfile?> AddAsync(BehavioralProfile profile, CancellationToken cancellationToken = default)
        {
            if (profile is null)
                return null;

            _context.BehavioralProfiles.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);

            return profile;
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var profile = await _context.BehavioralProfiles
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (profile is null)
                return;

            _context.BehavioralProfiles.Remove(profile);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<BehavioralProfile>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.BehavioralProfiles
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<BehavioralProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.BehavioralProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<BehavioralProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            // Актуальный профиль — последний завершённый опрос (Р5 2.1, Р6 2.3).
            return await _context.BehavioralProfiles
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.LastUpdatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<BehavioralProfile>> GetHistoryByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _context.BehavioralProfiles
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.LastUpdatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyCollection<Guid>> GetUserIdsWithProfilesAsync(CancellationToken ct = default)
        {
            return await _context.BehavioralProfiles
                .AsNoTracking()
                .Select(x => x.UserId)
                .Distinct()
                .ToListAsync(ct);
        }

        public async Task<BehavioralProfile?> UpdateAsync(BehavioralProfile profile, CancellationToken cancellationToken = default)
        {
            if (profile is null)
                return null;

            _context.BehavioralProfiles.Update(profile);
            await _context.SaveChangesAsync(cancellationToken);

            return profile;
        }
    }
}
