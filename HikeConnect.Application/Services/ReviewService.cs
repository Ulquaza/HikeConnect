using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using Microsoft.EntityFrameworkCore;

namespace HikeConnect.Application.Services
{
    public class ReviewService : IReviewService
    {
        private const int MaxCommentLength = 1024;

        private readonly IReviewRepository _reviewRepository;
        private readonly ITripRepository _tripRepository;
        private readonly IParticipationRequestRepository _participationRequestRepository;
        private readonly INotificationService _notificationService;

        public ReviewService(IReviewRepository reviewRepository, ITripRepository tripRepository, IParticipationRequestRepository participationRequestRepository, INotificationService notificationService)
        {
            _reviewRepository = reviewRepository;
            _tripRepository = tripRepository;
            _participationRequestRepository = participationRequestRepository;
            _notificationService = notificationService;
        }

        public async Task<ServiceResult<ReviewDto>> CreateAsync(Guid authorId, CreateReviewRequest request, CancellationToken ct = default)
        {
            if (request is null || authorId == Guid.Empty || request.TripId == Guid.Empty)
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            if (request.AdequacyRating is < 1 or > 5 || request.StressResistance is < 1 or > 5)
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            if (!Enum.IsDefined(request.Emotion))
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
            if (comment is { Length: > MaxCommentLength })
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            var trip = await _tripRepository.GetByIdAsync(request.TripId, ct);
            if (trip is null)
                return ServiceResult<ReviewDto>.Fail(ServiceError.NotFound);

            // Отзыв оставляют об инициаторе похода — сам инициатор себя не оценивает (Р4 4.4).
            if (trip.AuthorId == authorId)
                return ServiceResult<ReviewDto>.Fail(ServiceError.Forbidden);

            // Отзыв доступен только после завершения похода (Р2 2.2.3, Р4 4.4).
            if (trip.Status != TripStatus.Completed)
                return ServiceResult<ReviewDto>.Fail(ServiceError.Conflict);

            // Автор — участник похода с одобренной заявкой (Р4 4.4).
            var participation = await _participationRequestRepository.GetByTripAndUserAsync(trip.Id, authorId, ct);
            if (participation is null || participation.Status != ParticipationRequestStatus.Approved)
                return ServiceResult<ReviewDto>.Fail(ServiceError.Forbidden);

            // Не более одного отзыва об инициаторе похода (Р4 4.4).
            if (await _reviewRepository.ExistsForAuthorAndTripAsync(authorId, trip.Id, ct))
                return ServiceResult<ReviewDto>.Fail(ServiceError.Conflict);

            var review = new Review
            {
                Id = Guid.NewGuid(),
                TripId = trip.Id,
                AuthorId = authorId,
                TargetId = trip.AuthorId,
                Emotion = request.Emotion,
                AdequacyRating = request.AdequacyRating,
                StressResistance = request.StressResistance,
                Comment = comment,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _reviewRepository.AddAsync(review, ct);
            }
            catch (DbUpdateException)
            {
                // Параллельный отзыв уже прошёл — уникальный индекс (AuthorId, TripId).
                return ServiceResult<ReviewDto>.Fail(ServiceError.Conflict);
            }

            // Р8 1.4: уведомление о новом отзыве передаётся в NotificationService.
            await _notificationService.CreateAsync(trip.AuthorId, "review_created", "Новый отзыв", $"Оставлен новый отзыв о походе «{trip.Name}».", $"/trip/{trip.Id}", ct);

            return ServiceResult<ReviewDto>.Ok(MapToDto(review));
        }

        public async Task<ReviewSummaryDto> GetSummaryByUserAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return new ReviewSummaryDto { UserId = userId };

            var reviews = await _reviewRepository.GetByTargetIdAsync(userId, ct);
            var dtos = reviews.Select(MapToDto).ToList();

            return new ReviewSummaryDto
            {
                UserId = userId,
                ReviewsCount = dtos.Count,
                AverageRating = dtos.Count == 0 ? null : dtos.Average(r => (r.AdequacyRating + r.StressResistance) / 2d),
                AverageAdequacy = dtos.Count == 0 ? null : dtos.Average(r => (double)r.AdequacyRating),
                AverageStressResistance = dtos.Count == 0 ? null : dtos.Average(r => (double)r.StressResistance),
                Reviews = dtos
            };
        }

        public async Task<IReadOnlyList<ReviewDto>> GetByTripAsync(Guid tripId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty)
                return [];

            var reviews = await _reviewRepository.GetByTripIdAsync(tripId, ct);
            return reviews.Select(MapToDto).ToList();
        }

        public async Task<IReadOnlyList<ReviewDto>> GetAllAsync(CancellationToken ct = default)
        {
            var reviews = await _reviewRepository.GetAllAsync(ct);
            return reviews.Select(MapToDto).ToList();
        }

        public async Task<ServiceResult<ReviewDto>> UpdateAsync(Guid id, UpdateReviewRequest request, CancellationToken ct = default)
        {
            if (id == Guid.Empty || request is null)
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            if (request.AdequacyRating is < 1 or > 5 || request.StressResistance is < 1 or > 5)
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            if (!Enum.IsDefined(request.Emotion))
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
            if (comment is { Length: > MaxCommentLength })
                return ServiceResult<ReviewDto>.Fail(ServiceError.BadRequest);

            var existing = await _reviewRepository.GetByIdAsync(id, ct);
            if (existing is null)
                return ServiceResult<ReviewDto>.Fail(ServiceError.NotFound);

            existing.Emotion = request.Emotion;
            existing.AdequacyRating = request.AdequacyRating;
            existing.StressResistance = request.StressResistance;
            existing.Comment = comment;

            await _reviewRepository.UpdateAsync(existing, ct);
            return ServiceResult<ReviewDto>.Ok(MapToDto(existing));
        }

        public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
                return ServiceResult<bool>.Fail(ServiceError.BadRequest);

            var existing = await _reviewRepository.GetByIdAsync(id, ct);
            if (existing is null)
                return ServiceResult<bool>.Fail(ServiceError.NotFound);

            await _reviewRepository.DeleteAsync(id, ct);
            return ServiceResult<bool>.Ok(true);
        }

        private static ReviewDto MapToDto(Review review)
        {
            return new ReviewDto
            {
                Id = review.Id,
                TripId = review.TripId,
                TripName = review.Trip?.Name,
                AuthorId = review.AuthorId,
                AuthorFullName = review.Author?.FullName,
                AuthorUserName = review.Author?.UserName,
                AuthorAvatarUrl = review.Author?.AvatarUrl,
                TargetId = review.TargetId,
                TargetFullName = review.Target?.FullName,
                TargetUserName = review.Target?.UserName,
                Emotion = review.Emotion,
                AdequacyRating = review.AdequacyRating,
                StressResistance = review.StressResistance,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            };
        }
    }
}
