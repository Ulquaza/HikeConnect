namespace HikeConnect.Core.Entities
{
    public class Trip
    {
        public Guid Id { get; set; }
        public Guid AuthorId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public TripStatus Status { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>Требуемый темп: pace_comfort | pace_balanced | pace_sport; null — без требования.</summary>
        public string? RequiredPace { get; set; }

        /// <summary>Требования к стилю участника (jsonb).</summary>
        public TripFilters? Filters { get; set; }

        /// <summary>Необязательная точка маршрута на карте (широта).</summary>
        public double? Latitude { get; set; }

        /// <summary>Необязательная точка маршрута на карте (долгота).</summary>
        public double? Longitude { get; set; }

        public virtual User? Author { get; set; }

        public virtual ICollection<ParticipationRequest> ParticipationRequests { get; set; } = new List<ParticipationRequest>();
    }
}
