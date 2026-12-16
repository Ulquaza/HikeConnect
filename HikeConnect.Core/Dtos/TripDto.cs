using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Dtos
{
    /// <summary>Поход в ответах API: только поля карточки и данные автора, без навигаций сущности.</summary>
    public class TripDto
    {
        public Guid Id { get; set; }
        public Guid AuthorId { get; set; }
        public string? AuthorFullName { get; set; }
        public string? AuthorUserName { get; set; }
        public string? AuthorAvatarUrl { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public TripStatus Status { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? RequiredPace { get; set; }
        public TripFilters? Filters { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        public static TripDto From(Trip trip)
        {
            ArgumentNullException.ThrowIfNull(trip);

            return new TripDto
            {
                Id = trip.Id,
                AuthorId = trip.AuthorId,
                AuthorFullName = trip.Author?.FullName,
                AuthorUserName = trip.Author?.UserName,
                AuthorAvatarUrl = trip.Author?.AvatarUrl,
                Name = trip.Name,
                Description = trip.Description,
                Status = trip.Status,
                StartAt = trip.StartAt,
                EndAt = trip.EndAt,
                CreatedAt = trip.CreatedAt,
                RequiredPace = trip.RequiredPace,
                Latitude = trip.Latitude,
                Longitude = trip.Longitude,
                Filters = trip.Filters is null
                    ? null
                    : new TripFilters
                    {
                        ConflictStrategy = trip.Filters.ConflictStrategy,
                        RiskToleranceMin = trip.Filters.RiskToleranceMin,
                        RiskToleranceMax = trip.Filters.RiskToleranceMax,
                        DisciplineMin = trip.Filters.DisciplineMin
                    }
            };
        }
    }
}
