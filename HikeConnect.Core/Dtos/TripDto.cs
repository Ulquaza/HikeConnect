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
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public TripStatus Status { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime CreatedAt { get; set; }

        public static TripDto From(Trip trip)
        {
            ArgumentNullException.ThrowIfNull(trip);

            return new TripDto
            {
                Id = trip.Id,
                AuthorId = trip.AuthorId,
                AuthorFullName = trip.Author?.FullName,
                AuthorUserName = trip.Author?.UserName,
                Name = trip.Name,
                Description = trip.Description,
                Status = trip.Status,
                StartAt = trip.StartAt,
                CreatedAt = trip.CreatedAt
            };
        }
    }
}
