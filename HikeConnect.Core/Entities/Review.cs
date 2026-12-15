namespace HikeConnect.Core.Entities
{
    public enum ReviewEmotion
    {
        Like = 1,
        Dislike = 2
    }

    /// <summary>Отзыв участника завершённого похода об инициаторе (Р5 Review, Р2 F6).</summary>
    public class Review
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public Guid AuthorId { get; set; }
        public Guid TargetId { get; set; }
        public ReviewEmotion Emotion { get; set; }
        public int AdequacyRating { get; set; }
        public int StressResistance { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }

        public virtual Trip? Trip { get; set; }
        public virtual User? Author { get; set; }
        public virtual User? Target { get; set; }
    }
}
