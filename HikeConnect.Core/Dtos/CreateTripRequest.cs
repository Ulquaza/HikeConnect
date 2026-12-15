namespace HikeConnect.Core.Dtos
{
    public class CreateTripRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }

        /// <summary>pace_comfort | pace_balanced | pace_sport.</summary>
        public string? RequiredPace { get; set; }

        public Entities.TripFilters? Filters { get; set; }
    }
}
