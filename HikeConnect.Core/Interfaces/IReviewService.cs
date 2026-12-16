using HikeConnect.Core.Dtos;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    public interface IReviewService
    {
        Task<ServiceResult<ReviewDto>> CreateAsync(Guid authorId, CreateReviewRequest request, CancellationToken ct = default);
        Task<ReviewSummaryDto> GetSummaryByUserAsync(Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<ReviewDto>> GetByTripAsync(Guid tripId, CancellationToken ct = default);
        Task<IReadOnlyList<ReviewDto>> GetAllAsync(CancellationToken ct = default);

        /// <summary>Админское редактирование отзыва (Р2 F1, F6).</summary>
        Task<ServiceResult<ReviewDto>> UpdateAsync(Guid id, UpdateReviewRequest request, CancellationToken ct = default);

        /// <summary>Админское удаление отзыва (Р2 F1, F6).</summary>
        Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
