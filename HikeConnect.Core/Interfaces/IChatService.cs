using HikeConnect.Core.Dtos;
using HikeConnect.Core.Results;

namespace HikeConnect.Core.Interfaces
{
    public interface IChatService
    {
        /// <summary>Открыть диалог с собеседником; входящие сообщения помечаются прочитанными.</summary>
        Task<ServiceResult<ChatThreadDto>> GetThreadAsync(Guid tripId, Guid callerId, Guid interlocutorId, CancellationToken ct = default);

        Task<ServiceResult<MessageDto>> SendAsync(Guid tripId, Guid callerId, SendMessageRequest request, CancellationToken ct = default);

        Task<IReadOnlyList<ChatUnreadDto>> GetUnreadForTripAsync(Guid tripId, Guid callerId, CancellationToken ct = default);
    }
}
