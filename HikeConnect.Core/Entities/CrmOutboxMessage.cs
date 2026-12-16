namespace HikeConnect.Core.Entities
{
    /// <summary>
    /// Очередь асинхронной синхронизации поведенческого профиля с Twenty CRM (Р6 сообщение 12, Р8 1.4).
    /// Запись создаётся после сохранения профиля и обрабатывается фоновым воркером.
    /// </summary>
    public class CrmOutboxMessage
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid ProfileId { get; set; }
        public CrmOutboxStatus Status { get; set; }
        public int Attempts { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime NextAttemptAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string? LastError { get; set; }
    }
}
