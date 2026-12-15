using HikeConnect.Core.Dtos;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    public interface IReviewService
    {
        Task<ServiceResult<ReviewDto>> CreateAsync(Guid authorId, CreateReviewRequest request, CancellationToken ct = default);
        Task<ReviewSummaryDto> GetSummaryByUserAsync(Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<ReviewDto>> GetByTripAsync(Guid tripId, CancellationToken ct = default);
    }
}
