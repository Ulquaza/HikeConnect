namespace HikeConnect.Core.Entities
{
    /// <summary>
    /// Требования похода к стилю участника (Trip.filters, Р5). Хранится в jsonb.
    /// Пустые поля означают отсутствие требования.
    /// </summary>
    public class TripFilters
    {
        /// <summary>Требуемая стратегия в конфликте: conflict_compromise | conflict_direct | conflict_avoid.</summary>
        public string? ConflictStrategy { get; set; }

        public int? RiskToleranceMin { get; set; }
        public int? RiskToleranceMax { get; set; }
        public int? DisciplineMin { get; set; }
    }
}
