namespace HikeConnect.Core.Dtos
{
    /// <summary>Диалог инициатора похода с кандидатом: собеседник, право писать и сообщения.</summary>
    public class ChatThreadDto
    {
        public Guid InterlocutorId { get; set; }
        public string? InterlocutorFullName { get; set; }
        public string? InterlocutorUserName { get; set; }
        public string? InterlocutorAvatarUrl { get; set; }

        /// <summary>false — переписка только на чтение (заявка отклонена/отменена).</summary>
        public bool CanSend { get; set; }

        public IReadOnlyList<MessageDto> Messages { get; set; } = [];
    }
}
