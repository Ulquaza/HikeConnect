using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;

namespace HikeConnect.Application.Services
{
    public class TripService : ITripService
    {
        private static readonly HashSet<string> AllowedPaceKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "pace_comfort",
            "pace_balanced",
            "pace_sport"
        };

        private static readonly HashSet<string> AllowedConflictKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "conflict_compromise",
            "conflict_direct",
            "conflict_avoid"
        };

        private readonly ITripRepository _tripRepository;
        private readonly IReviewRepository _reviewRepository;

        public TripService(ITripRepository tripRepository, IReviewRepository reviewRepository)
        {
            _tripRepository = tripRepository;
            _reviewRepository = reviewRepository;
        }

        public async Task<Trip?> CreateAsync(CreateTripRequest request, Guid userId, CancellationToken ct = default)
        {
            if (request is null)
                return null;

            var startAt = ToUtcTimestamp(request.StartAt);
            var endAt = ToUtcTimestamp(request.EndAt);

            if (!TryValidateAndNormalize(request.EndAt, startAt, endAt, request.RequiredPace, request.Filters,
                    out var requiredPace, out var filters))
                return null;

            var trip = new Trip
            {
                Name = request.Name,
                Description = request.Description,
                StartAt = startAt,
                EndAt = endAt,
                RequiredPace = requiredPace,
                Filters = filters
            };

            trip.AuthorId = userId;
            trip.Status = TripStatus.Planned;
            trip.CreatedAt = DateTime.UtcNow;

            return await _tripRepository.AddAsync(trip, ct);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
                return false;

            var trip = await _tripRepository.GetByIdAsync(id, ct);
            if (trip is null)
                return false;

            await _tripRepository.DeleteAsync(id, ct);
            return true;
        }

        public async Task<IReadOnlyList<Trip>> GetAllAsync(CancellationToken ct = default)
        {
            return await _tripRepository.GetAllAsync(ct);
        }

        public async Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
                return null;

            return await _tripRepository.GetByIdAsync(id, ct);
        }

        public async Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return [];

            return await _tripRepository.GetByUserIdAsync(userId, ct);
        }

        public async Task<IReadOnlyList<TripHistoryItemDto>> GetHistoryAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return [];

            var trips = await _tripRepository.GetCompletedHistoryForUserAsync(userId, ct);
            var ratings = await _reviewRepository.GetAverageRatingsByTripForTargetAsync(userId, ct);

            return trips.Select(trip =>
            {
                var isOrganizer = trip.AuthorId == userId;
                double? average = isOrganizer && ratings.TryGetValue(trip.Id, out var rating) ? rating : null;

                return new TripHistoryItemDto
                {
                    TripId = trip.Id,
                    Name = trip.Name,
                    StartAt = trip.StartAt,
                    EndAt = trip.EndAt,
                    IsOrganizer = isOrganizer,
                    AverageRating = average
                };
            }).ToList();
        }

        /// <summary>Открыть набор: Ongoing → Planned, только до startAt (Р7 табл. 2, Р7 3.3).</summary>
        public async Task<ServiceResult<Trip>> PublishAsync(Guid tripId, Guid userId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);
            if (trip.AuthorId != userId)
                return ServiceResult<Trip>.Fail(ServiceError.Forbidden);

            // Завершённый поход не возвращается в Planned (перехода из Completed нет).
            if (trip.Status == TripStatus.Completed)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            // Набор уже открыт — повторный вызов ничего не меняет.
            if (trip.Status == TripStatus.Planned)
                return ServiceResult<Trip>.Ok(trip);

            // После startAt операции набора недоступны (Р7 3.3).
            if (DateTime.UtcNow >= trip.StartAt)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            trip.Status = TripStatus.Planned;
            var updated = await _tripRepository.UpdateAsync(trip, ct);
            return ServiceResult<Trip>.Ok(updated ?? trip);
        }

        /// <summary>Закрыть набор: Planned → Ongoing, только до startAt (Р7 табл. 2, Р7 3.3).</summary>
        public async Task<ServiceResult<Trip>> UnpublishAsync(Guid tripId, Guid userId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);
            if (trip.AuthorId != userId)
                return ServiceResult<Trip>.Fail(ServiceError.Forbidden);

            if (trip.Status == TripStatus.Completed)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            // Набор уже закрыт — повторный вызов ничего не меняет.
            if (trip.Status == TripStatus.Ongoing)
                return ServiceResult<Trip>.Ok(trip);

            // После startAt операции набора недоступны (Р7 3.3).
            if (DateTime.UtcNow >= trip.StartAt)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            trip.Status = TripStatus.Ongoing;
            var updated = await _tripRepository.UpdateAsync(trip, ct);
            return ServiceResult<Trip>.Ok(updated ?? trip);
        }

        /// <summary>Правка похода: только свои поля и только до даты начала (Р7 3.2).</summary>
        public async Task<ServiceResult<Trip>> UpdateAsync(Guid tripId, UpdateTripRequest request, Guid userId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return ServiceResult<Trip>.Fail(ServiceError.NotFound);
            if (trip.AuthorId != userId)
                return ServiceResult<Trip>.Fail(ServiceError.Forbidden);

            if (trip.Status == TripStatus.Completed)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            if (DateTime.UtcNow >= trip.StartAt)
                return ServiceResult<Trip>.Fail(ServiceError.Conflict);

            var startAt = ToUtcTimestamp(request.StartAt);
            var endAt = ToUtcTimestamp(request.EndAt);

            if (!TryValidateAndNormalize(request.EndAt, startAt, endAt, request.RequiredPace, request.Filters,
                    out var requiredPace, out var filters))
                return ServiceResult<Trip>.Fail(ServiceError.BadRequest);

            trip.Name = request.Name;
            trip.Description = request.Description;
            trip.StartAt = startAt;
            trip.EndAt = endAt;
            trip.RequiredPace = requiredPace;
            trip.Filters = filters;

            var updated = await _tripRepository.UpdateAsync(trip, ct);
            return ServiceResult<Trip>.Ok(updated ?? trip);
        }

        private static bool TryValidateAndNormalize(DateTime rawEndAt, DateTime startAt, DateTime endAt, string? requiredPace, TripFilters? filters, out string? normalizedPace, out TripFilters? normalizedFilters)
        {
            normalizedPace = null;
            normalizedFilters = null;

            if (rawEndAt == default || endAt < startAt)
                return false;

            if (!string.IsNullOrWhiteSpace(requiredPace))
            {
                var pace = requiredPace.Trim();
                if (!AllowedPaceKeys.Contains(pace))
                    return false;

                normalizedPace = pace.ToLowerInvariant();
            }

            if (filters is not null)
            {
                var normalized = new TripFilters
                {
                    ConflictStrategy = string.IsNullOrWhiteSpace(filters.ConflictStrategy)
                        ? null
                        : filters.ConflictStrategy.Trim().ToLowerInvariant(),
                    RiskToleranceMin = filters.RiskToleranceMin,
                    RiskToleranceMax = filters.RiskToleranceMax,
                    DisciplineMin = filters.DisciplineMin
                };

                if (normalized.ConflictStrategy is not null && !AllowedConflictKeys.Contains(normalized.ConflictStrategy))
                    return false;

                if (!IsValidPercent(normalized.RiskToleranceMin) ||
                    !IsValidPercent(normalized.RiskToleranceMax) ||
                    !IsValidPercent(normalized.DisciplineMin))
                    return false;

                if (normalized.RiskToleranceMin.HasValue && normalized.RiskToleranceMax.HasValue &&
                    normalized.RiskToleranceMin > normalized.RiskToleranceMax)
                    return false;

                if (normalized.ConflictStrategy is not null ||
                    normalized.RiskToleranceMin.HasValue ||
                    normalized.RiskToleranceMax.HasValue ||
                    normalized.DisciplineMin.HasValue)
                    normalizedFilters = normalized;
            }

            return true;
        }

        private static bool IsValidPercent(int? value) => value is null or >= 0 and <= 100;

        /// <summary>
        /// Npgsql (PostgreSQL timestamptz) принимает только UTC; Blazor InputDate даёт Local.
        /// </summary>
        private static DateTime ToUtcTimestamp(DateTime value) =>
            value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
                _ => value.ToUniversalTime()
            };
    }
}
