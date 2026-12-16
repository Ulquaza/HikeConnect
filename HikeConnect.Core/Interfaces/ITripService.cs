using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    public interface ITripService
    {
        Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken ct = default);
        Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

        Task<Trip?> CreateAsync(CreateTripRequest trip, Guid userId, CancellationToken ct = default);

        /// <summary>История завершённых походов пользователя с оценками организатора (Р1 3.2 «история походов»).</summary>
        Task<IReadOnlyList<TripHistoryItemDto>> GetHistoryAsync(Guid userId, CancellationToken ct = default);

        /// <summary>Правка похода до даты начала (Р7 3.2: update(request) доступен только до startAt).</summary>
        Task<ServiceResult<Trip>> UpdateAsync(Guid tripId, UpdateTripRequest request, Guid userId, CancellationToken ct = default);

        /// <summary>
        /// Автоматические переходы по датам (Р7 табл. 2): startAt → Ongoing, endAt + 1 день → Completed.
        /// Возвращает количество изменённых походов.
        /// </summary>
        Task<int> ApplyAutomaticTransitionsAsync(CancellationToken ct = default);

        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);

        /// <summary>Открытие набора: Ongoing → Planned, только до startAt (Р7 табл. 2).</summary>
        Task<ServiceResult<Trip>> PublishAsync(Guid tripId, Guid userId, bool isAdmin = false, CancellationToken ct = default);

        /// <summary>Закрытие набора: Planned → Ongoing, только до startAt (Р7 табл. 2).</summary>
        Task<ServiceResult<Trip>> UnpublishAsync(Guid tripId, Guid userId, bool isAdmin = false, CancellationToken ct = default);
    }
}
