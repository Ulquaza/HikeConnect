using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Dtos
{
    public class ReviewDto
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public string? TripName { get; set; }
        public Guid AuthorId { get; set; }
        public string? AuthorFullName { get; set; }
        public string? AuthorUserName { get; set; }
        public string? AuthorAvatarUrl { get; set; }
        public Guid TargetId { get; set; }
        public string? TargetFullName { get; set; }
        public string? TargetUserName { get; set; }
        public ReviewEmotion Emotion { get; set; }
        public int AdequacyRating { get; set; }
        public int StressResistance { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
