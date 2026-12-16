namespace HikeConnect.Core.Dtos
{
    /// <summary>Количество непрочитанных сообщений от пользователя в рамках похода.</summary>
    public class ChatUnreadDto
    {
        public Guid UserId { get; set; }
        public int Count { get; set; }
    }
}
