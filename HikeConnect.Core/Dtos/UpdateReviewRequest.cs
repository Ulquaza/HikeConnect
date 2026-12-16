namespace HikeConnect.Core.Dtos
{
    /// <summary>Админское редактирование отзыва (Р2 F1, F6): автор, получатель и поход не меняются.</summary>
    public class UpdateReviewRequest
    {
        public Entities.ReviewEmotion Emotion { get; set; }
        public int AdequacyRating { get; set; }
        public int StressResistance { get; set; }
        public string? Comment { get; set; }
    }
}
