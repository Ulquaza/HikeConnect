using System.ComponentModel.DataAnnotations;

namespace HikeConnect.Core.Dtos
{
    public class SendMessageRequest
    {
        public Guid RecipientId { get; set; }

        [Required]
        [MaxLength(2048)]
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Количество непрочитанных сообщений от пользователя в рамках похода.</summary>
    public class ChatUnreadDto
    {
        public Guid UserId { get; set; }
        public int Count { get; set; }
    }
}
