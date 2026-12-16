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

        /// <summary>Походы, которым нужен автоматический переход статуса на момент nowUtc (Р7 табл. 2).</summary>
        Task<IReadOnlyList<Trip>> GetForLifecycleAsync(DateTime nowUtc, CancellationToken ct = default);

        /// <summary>Завершённые походы с подписанными участниками (для напоминаний об отзыве).</summary>
        Task<IReadOnlyList<Trip>> GetCompletedWithApprovedParticipantsAsync(CancellationToken ct = default);

        Task<Trip?> AddAsync(Trip trip, CancellationToken ct = default);
        Task<Trip?> UpdateAsync(Trip trip, CancellationToken ct = default);
        Task UpdateRangeAsync(IReadOnlyCollection<Trip> trips, CancellationToken ct = default);
        Task DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
