using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Interfaces
{
    public interface IMessageRepository
    {
        Task<Message?> AddAsync(Message message, CancellationToken ct = default);

        /// <summary>Сообщения диалога между двумя пользователями в рамках похода, по порядку отправки.</summary>
        Task<IReadOnlyList<Message>> GetThreadAsync(Guid tripId, Guid firstUserId, Guid secondUserId, CancellationToken ct = default);

        /// <summary>Непрочитанные сообщения получателя в рамках похода.</summary>
        Task<IReadOnlyList<Message>> GetUnreadForRecipientInTripAsync(Guid tripId, Guid recipientId, CancellationToken ct = default);

        /// <summary>Помечает прочитанными сообщения от одного пользователя другому в рамках похода.</summary>
        Task MarkThreadAsReadAsync(Guid tripId, Guid senderId, Guid recipientId, CancellationToken ct = default);
    }
}
