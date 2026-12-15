using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;

namespace HikeConnect.Application.Services
{
    public class ChatService : IChatService
    {
        private const int MaxTextLength = 2048;

        private readonly IMessageRepository _messageRepository;
        private readonly ITripRepository _tripRepository;
        private readonly IParticipationRequestRepository _participationRequestRepository;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public ChatService(IMessageRepository messageRepository, ITripRepository tripRepository, IParticipationRequestRepository participationRequestRepository, IAuthService authService, INotificationService notificationService)
        {
            _messageRepository = messageRepository;
            _tripRepository = tripRepository;
            _participationRequestRepository = participationRequestRepository;
            _authService = authService;
            _notificationService = notificationService;
        }

        public async Task<ServiceResult<ChatThreadDto>> GetThreadAsync(Guid tripId, Guid callerId, Guid interlocutorId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty || callerId == Guid.Empty || interlocutorId == Guid.Empty)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.NotFound);

            if (callerId == interlocutorId)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.BadRequest);

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.NotFound);

            var candidateId = ResolveCandidateId(trip, callerId, interlocutorId);
            if (candidateId is null)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.Forbidden);

            // Диалог существует только в контексте заявки кандидата на этот поход.
            var participation = await _participationRequestRepository.GetByTripAndUserAsync(tripId, candidateId.Value, ct);
            if (participation is null)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.Forbidden);

            var interlocutor = await _authService.GetUserByIdAsync(interlocutorId);
            if (interlocutor is null)
                return ServiceResult<ChatThreadDto>.Fail(ServiceError.NotFound);

            // Открытие диалога помечает входящие сообщения прочитанными (Р2 U1: признак непрочитанного).
            await _messageRepository.MarkThreadAsReadAsync(tripId, interlocutorId, callerId, ct);
            var messages = await _messageRepository.GetThreadAsync(tripId, callerId, interlocutorId, ct);

            return ServiceResult<ChatThreadDto>.Ok(new ChatThreadDto
            {
                InterlocutorId = interlocutorId,
                InterlocutorFullName = interlocutor.FullName,
                InterlocutorUserName = interlocutor.UserName,
                InterlocutorAvatarUrl = interlocutor.AvatarUrl,
                CanSend = participation.Status is ParticipationRequestStatus.Pending or ParticipationRequestStatus.Approved,
                Messages = messages.Select(MapToDto).ToList()
            });
        }

        public async Task<ServiceResult<MessageDto>> SendAsync(Guid tripId, Guid callerId, SendMessageRequest request, CancellationToken ct = default)
        {
            if (request is null || tripId == Guid.Empty || callerId == Guid.Empty || request.RecipientId == Guid.Empty)
                return ServiceResult<MessageDto>.Fail(ServiceError.BadRequest);

            var text = request.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength)
                return ServiceResult<MessageDto>.Fail(ServiceError.BadRequest);

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return ServiceResult<MessageDto>.Fail(ServiceError.NotFound);

            var candidateId = ResolveCandidateId(trip, callerId, request.RecipientId);
            if (candidateId is null)
                return ServiceResult<MessageDto>.Fail(ServiceError.Forbidden);
            if (candidateId == callerId)
                return ServiceResult<MessageDto>.Fail(ServiceError.BadRequest);

            var participation = await _participationRequestRepository.GetByTripAndUserAsync(tripId, candidateId.Value, ct);
            if (participation is null)
                return ServiceResult<MessageDto>.Fail(ServiceError.Forbidden);

            // После решения по заявке переписка доступна только на чтение.
            if (participation.Status is not (ParticipationRequestStatus.Pending or ParticipationRequestStatus.Approved))
                return ServiceResult<MessageDto>.Fail(ServiceError.Conflict);

            var recipient = await _authService.GetUserByIdAsync(request.RecipientId);
            if (recipient is null)
                return ServiceResult<MessageDto>.Fail(ServiceError.NotFound);

            var message = new Message
            {
                Id = Guid.NewGuid(),
                TripId = tripId,
                SenderId = callerId,
                RecipientId = request.RecipientId,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };

            await _messageRepository.AddAsync(message, ct);

            // In-app уведомление о новом сообщении (согласовано в этапе 3).
            var sender = await _authService.GetUserByIdAsync(callerId);
            var senderName = !string.IsNullOrWhiteSpace(sender?.FullName)
                ? sender!.FullName
                : sender?.UserName ?? "Участник";

            await _notificationService.CreateAsync(
                request.RecipientId,
                "chat_message",
                "Новое сообщение",
                $"{senderName}: {Truncate(text, 200)}",
                $"/trip/{tripId}/chat/{callerId}",
                ct);

            return ServiceResult<MessageDto>.Ok(MapToDto(message));
        }

        public async Task<IReadOnlyList<ChatUnreadDto>> GetUnreadForTripAsync(Guid tripId, Guid callerId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty || callerId == Guid.Empty)
                return [];

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return [];

            var unread = await _messageRepository.GetUnreadForRecipientInTripAsync(tripId, callerId, ct);
            return unread
                .GroupBy(message => message.SenderId)
                .Select(group => new ChatUnreadDto { UserId = group.Key, Count = group.Count() })
                .ToList();
        }

        /// <summary>
        /// Кто из пары является кандидатом (автором заявки), а кто инициатором.
        /// Возвращает id кандидата или null, если пара не соответствует походу.
        /// </summary>
        private static Guid? ResolveCandidateId(Trip trip, Guid callerId, Guid interlocutorId)
        {
            if (callerId == trip.AuthorId)
                return interlocutorId == trip.AuthorId ? null : interlocutorId;

            return interlocutorId == trip.AuthorId ? callerId : null;
        }

        private static string Truncate(string value, int maxLength)
        {
            return value.Length <= maxLength ? value : value[..maxLength];
        }

        private static MessageDto MapToDto(Message message)
        {
            return new MessageDto
            {
                Id = message.Id,
                TripId = message.TripId,
                SenderId = message.SenderId,
                RecipientId = message.RecipientId,
                Text = message.Text,
                CreatedAt = message.CreatedAt,
                ReadAt = message.ReadAt
            };
        }
    }
}
