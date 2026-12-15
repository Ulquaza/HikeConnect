namespace HikeConnect.Core.Entities
{
    /// <summary>
    /// Сообщение переписки инициатора похода с кандидатом (Р2 L2 шаг 4, Р1 3.2 «чат с лидером»).
    /// Диалог определяется походом и парой отправитель/получатель.
    /// </summary>
    public class Message
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public Guid SenderId { get; set; }
        public Guid RecipientId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        /// <summary>Когда получатель прочитал сообщение; null — ещё не прочитано.</summary>
        public DateTime? ReadAt { get; set; }

        public virtual Trip? Trip { get; set; }
        public virtual User? Sender { get; set; }
        public virtual User? Recipient { get; set; }
    }
}
