using HikeConnect.Core.Dtos;

namespace HikeConnect.Core.Dtos
{
    public class CreateReviewRequest
    {
        public Guid TripId { get; set; }
        public Entities.ReviewEmotion Emotion { get; set; }
        public int AdequacyRating { get; set; }
        public int StressResistance { get; set; }
        public string? Comment { get; set; }
    }
}
