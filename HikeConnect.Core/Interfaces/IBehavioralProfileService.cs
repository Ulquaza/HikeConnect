using HikeConnect.Core.Dtos;

namespace HikeConnect.Core.Interfaces
{
    public interface IBehavioralProfileService
    {
        /// <summary>Каждый завершённый опрос создаёт новую запись профиля (Р6 2.3); предыдущие остаются в истории.</summary>
        Task<BehavioralProfileDto?> CreateAsync(BehavioralSurveySubmissionRequest request, Guid userId, CancellationToken cancellationToken = default);

        /// <summary>История прохождений опроса пользователя, от новых к старым.</summary>
        Task<IReadOnlyList<BehavioralProfileDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default);

        Task<BehavioralProfileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<BehavioralProfileDto?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BehavioralProfileDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
