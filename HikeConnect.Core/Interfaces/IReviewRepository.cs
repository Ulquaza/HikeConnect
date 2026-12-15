using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface IReviewRepository
    {
        Task<Review?> AddAsync(Review review, CancellationToken ct = default);
        Task<bool> ExistsForAuthorAndTripAsync(Guid authorId, Guid tripId, CancellationToken ct = default);
        Task<IReadOnlyList<Review>> GetByTargetIdAsync(Guid targetId, CancellationToken ct = default);
        Task<IReadOnlyList<Review>> GetByTripIdAsync(Guid tripId, CancellationToken ct = default);

        /// <summary>Средняя итоговая оценка получателя по каждому походу (для истории походов).</summary>
        Task<IReadOnlyDictionary<Guid, double>> GetAverageRatingsByTripForTargetAsync(Guid targetId, CancellationToken ct = default);
    }
}
