namespace HikeConnect.Core.Entities
{
    /// <summary>In-app уведомление пользователя (Р2 F7, Р8 NotificationService).</summary>
    public class Notification
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }

        /// <summary>Код события: request_created, request_approved, request_rejected, trip_changed, review_created, chat_message и т.д.</summary>
        public string Type { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;

        /// <summary>Внутренний маршрут перехода, например /trip/{id}.</summary>
        public string? Link { get; set; }

        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }

        public virtual User? User { get; set; }
    }
}
