namespace HikeConnect.Core.Dtos
{
    /// <summary>Репутация пользователя: средние оценки и список отзывов о нём (Р2 U3/U4, Р1 4.6).</summary>
    public class ReviewSummaryDto
    {
        public Guid UserId { get; set; }
        public int ReviewsCount { get; set; }

        /// <summary>Средняя итоговая оценка (среднее по адекватности и стрессоустойчивости); null, если отзывов нет.</summary>
        public double? AverageRating { get; set; }

        public double? AverageAdequacy { get; set; }
        public double? AverageStressResistance { get; set; }

        public IReadOnlyList<ReviewDto> Reviews { get; set; } = [];
    }
}
