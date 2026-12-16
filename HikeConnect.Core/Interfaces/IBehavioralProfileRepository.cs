using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface IBehavioralProfileRepository
    {
        Task<BehavioralProfile?> AddAsync(BehavioralProfile profile, CancellationToken cancellationToken = default);

        Task<BehavioralProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<BehavioralProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BehavioralProfile>> GetHistoryByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>Пользователи, у которых есть хотя бы один сохранённый поведенческий профиль (для напоминаний об опросе).</summary>
        Task<IReadOnlyCollection<Guid>> GetUserIdsWithProfilesAsync(CancellationToken ct = default);
        Task<IReadOnlyList<BehavioralProfile>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<BehavioralProfile?> UpdateAsync(BehavioralProfile profile, CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
