using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Infrastructure.Repositories
{
    internal class ReviewRepository : IReviewRepository
    {
        private readonly HikeConnectContext _context;

        public ReviewRepository(HikeConnectContext context)
        {
            _context = context;
        }

        public async Task<Review?> AddAsync(Review review, CancellationToken ct = default)
        {
            if (review is null)
                return null;

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync(ct);

            return review;
        }

        public async Task<bool> ExistsForAuthorAndTripAsync(Guid authorId, Guid tripId, CancellationToken ct = default)
        {
            return await _context.Reviews
                .AsNoTracking()
                .AnyAsync(x => x.AuthorId == authorId && x.TripId == tripId, ct);
        }

        public async Task<IReadOnlyList<Review>> GetByTargetIdAsync(Guid targetId, CancellationToken ct = default)
        {
            return await _context.Reviews
                .AsNoTracking()
                .Include(x => x.Author)
                .Include(x => x.Trip)
                .Where(x => x.TargetId == targetId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<Review>> GetByTripIdAsync(Guid tripId, CancellationToken ct = default)
        {
            return await _context.Reviews
                .AsNoTracking()
                .Include(x => x.Author)
                .Include(x => x.Trip)
                .Where(x => x.TripId == tripId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyDictionary<Guid, double>> GetAverageRatingsByTripForTargetAsync(Guid targetId, CancellationToken ct = default)
        {
            var rows = await _context.Reviews
                .AsNoTracking()
                .Where(x => x.TargetId == targetId)
                .GroupBy(x => x.TripId)
                .Select(group => new
                {
                    TripId = group.Key,
                    Adequacy = group.Average(x => x.AdequacyRating),
                    Stress = group.Average(x => x.StressResistance)
                })
                .ToListAsync(ct);

            return rows.ToDictionary(row => row.TripId, row => (row.Adequacy + row.Stress) / 2d);
        }
    }
}
