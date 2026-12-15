using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface ITripRepository
    {
        Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken ct = default);
        Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

        /// <summary>Завершённые походы, где пользователь — организатор или принятый участник.</summary>
        Task<IReadOnlyList<Trip>> GetCompletedHistoryForUserAsync(Guid userId, CancellationToken ct = default);

        Task<Trip?> AddAsync(Trip trip, CancellationToken ct = default);
        Task<Trip?> UpdateAsync(Trip trip, CancellationToken ct = default);
        Task DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
