using HikeConnect.Core.Dtos;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    public interface IParticipationRequestService
    {
        Task<ParticipationRequestDto?> CreateAsync(Guid tripId, Guid userId, string? applicantComment = null, CancellationToken ct = default);

        Task<ParticipationRequestDto?> GetByIdAsync(Guid id, Guid callerId, bool isAdmin, CancellationToken ct = default);

        /// <summary>
        /// Заявки похода. Инициатору возвращаются все заявки с совместимостью по кандидатам,
        /// остальным — только принятые участники и собственная заявка (Р2 F1, Р3 1.3, L2).
        /// </summary>
        Task<IReadOnlyList<ParticipationRequestDto>> GetByTripIdAsync(Guid tripId, Guid callerId, CancellationToken ct = default);

        Task<IReadOnlyList<ParticipationRequestDto>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

        Task DeleteAsync(Guid requestId, CancellationToken ct = default);

        Task<ServiceResult<ParticipationRequestDto>> ApproveAsync(Guid requestId, Guid organizerId, CancellationToken ct = default);
        Task<ServiceResult<ParticipationRequestDto>> RejectAsync(Guid requestId, Guid organizerId, CancellationToken ct = default);
        Task<ServiceResult<ParticipationRequestDto>> CancelAsync(Guid requestId, Guid userId, CancellationToken ct = default);
    }
}
