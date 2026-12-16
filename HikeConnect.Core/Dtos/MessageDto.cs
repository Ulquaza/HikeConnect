namespace HikeConnect.Core.Dtos
{
    public class MessageDto
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public Guid SenderId { get; set; }
        public Guid RecipientId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }
}
