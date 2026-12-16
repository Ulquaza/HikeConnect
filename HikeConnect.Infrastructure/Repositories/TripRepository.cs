using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class TripRepository : ITripRepository
    {
        private readonly HikeConnectContext _context;

        public TripRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<Trip?> AddAsync(Trip trip, CancellationToken ct = default)
        {
            if (trip is null)
                return null;

            _context.Trips.Add(trip);
            await _context.SaveChangesAsync(ct);

            return trip;
        }

        public async Task DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var trip = await _context.Trips.FirstOrDefaultAsync(x => x.Id == id, ct);

            if (trip is null)
                return;

            _context.Trips.Remove(trip);
            await _context.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken ct = default)
        {
            return await _context.Trips
                .AsNoTracking()
                .Include(x => x.Author)
                .ToListAsync(ct);
        }

        public async Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _context.Trips
                .Include(x => x.Author)
                .FirstOrDefaultAsync(x => x.Id == id, ct);
        }

        public async Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            return await _context.Trips
                .Where(x => x.AuthorId == userId)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Trip>> GetCompletedHistoryForUserAsync(Guid userId, CancellationToken ct = default)
        {
            return await _context.Trips
                .AsNoTracking()
                .Where(x => x.Status == TripStatus.Completed &&
                    (x.AuthorId == userId ||
                     x.ParticipationRequests.Any(r => r.UserId == userId && r.Status == ParticipationRequestStatus.Approved)))
                .OrderByDescending(x => x.StartAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Trip>> GetForLifecycleAsync(DateTime nowUtc, CancellationToken ct = default)
        {
            var completionHorizon = nowUtc.AddDays(-1);

            return await _context.Trips
                .Where(x => x.Status != TripStatus.Completed && (x.StartAt <= nowUtc || x.EndAt <= completionHorizon))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Trip>> GetCompletedWithApprovedParticipantsAsync(CancellationToken ct = default)
        {
            return await _context.Trips
                .AsNoTracking()
                .Include(x => x.ParticipationRequests)
                .Where(x => x.Status == TripStatus.Completed && x.ParticipationRequests.Any(r => r.Status == ParticipationRequestStatus.Approved))
                .ToListAsync(ct);
        }

        public async Task UpdateRangeAsync(IReadOnlyCollection<Trip> trips, CancellationToken ct = default)
        {
            if (trips.Count == 0)
                return;

            foreach (var trip in trips)
                _context.Entry(trip).State = EntityState.Modified;

            await _context.SaveChangesAsync(ct);
        }

        public async Task<Trip?> UpdateAsync(Trip trip, CancellationToken ct = default)
        {
            if (trip is null)
                return null;

            // Меняем только сам поход: Update() обошёл бы граф и пометил загруженного Author как изменённого.
            _context.Entry(trip).State = EntityState.Modified;
            await _context.SaveChangesAsync(ct);

            return trip;
        }
    }
}
