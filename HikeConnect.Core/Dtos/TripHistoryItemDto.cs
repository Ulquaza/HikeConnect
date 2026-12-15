namespace HikeConnect.Core.Dtos
{
    /// <summary>Запись истории походов пользователя: завершённый поход и оценка организатора участниками.</summary>
    public class TripHistoryItemDto
    {
        public Guid TripId { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public bool IsOrganizer { get; set; }

        /// <summary>Средняя оценка пользователя-организатора от участников этого похода; у участников её нет.</summary>
        public double? AverageRating { get; set; }
    }
}
