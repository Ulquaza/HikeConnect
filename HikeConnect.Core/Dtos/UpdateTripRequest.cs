namespace HikeConnect.Core.Dtos
{
    /// <summary>
    /// Редактируемые поля похода (Р7 3.2: update(request) меняет только данные похода).
    /// Статус, автор и дата создания через API не меняются.
    /// </summary>
    public class UpdateTripRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }

        /// <summary>pace_comfort | pace_balanced | pace_sport.</summary>
        public string? RequiredPace { get; set; }

        public Entities.TripFilters? Filters { get; set; }

        /// <summary>Необязательная точка на карте: широта и долгота задаются только вместе.</summary>
        public double? Latitude { get; set; }

        public double? Longitude { get; set; }
    }
}
