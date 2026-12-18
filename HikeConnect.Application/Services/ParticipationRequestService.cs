using HikeConnect.Core.Dtos;
using HikeConnect.Core.Entities;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HikeConnect.Application.Services
{
    public class ParticipationRequestService : IParticipationRequestService
    {
        private readonly IParticipationRequestRepository _participationRequestRepository;
        private readonly ITripRepository _tripRepository;
        private readonly ICompatibilityReportService _compatibilityReportService;
        private readonly IBehavioralProfileRepository _behavioralProfileRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<ParticipationRequestService> _logger;

        public ParticipationRequestService(IParticipationRequestRepository participationRequestRepository, ITripRepository tripRepository, ICompatibilityReportService compatibilityReportService, IBehavioralProfileRepository behavioralProfileRepository, INotificationService notificationService, ILogger<ParticipationRequestService> logger)
        {
            _participationRequestRepository = participationRequestRepository;
            _tripRepository = tripRepository;
            _compatibilityReportService = compatibilityReportService;
            _behavioralProfileRepository = behavioralProfileRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<ParticipationRequestDto?> CreateAsync(Guid tripId, Guid userId, string? applicantComment = null, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty || userId == Guid.Empty)
                return null;

            var comment = string.IsNullOrWhiteSpace(applicantComment) ? null : applicantComment.Trim();
            if (comment is { Length: > 1024 })
                return null;

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null || trip.AuthorId == userId)
                return null;

            // Заявки принимаются только когда набор открыт и поход ещё не начался (Р7 табл. 1).
            if (trip.Status != TripStatus.Planned || DateTime.UtcNow >= trip.StartAt)
                return null;

            // Повторная подача заявки на тот же поход не допускается (Р2 T3).
            var existingRequest = await _participationRequestRepository.GetByTripAndUserAsync(tripId, userId, ct);
            if (existingRequest is not null)
                return MapToDto(existingRequest);

            var request = new ParticipationRequest
            {
                TripId = tripId,
                UserId = userId,
                Status = ParticipationRequestStatus.Pending,
                AppliedAt = DateTime.UtcNow,
                ApplicantComment = comment
            };

            ParticipationRequest? created;
            try
            {
                created = await _participationRequestRepository.AddAsync(request, ct);
            }
            catch (DbUpdateException)
            {
                // Параллельная заявка успела вставиться раньше — уникальный индекс (TripId, UserId) её отклонил.
                var concurrent = await _participationRequestRepository.GetByTripAndUserAsync(tripId, userId, ct);
                return concurrent is null ? null : MapToDto(concurrent);
            }

            // Р2 F5: при подаче заявки расчёт совместимости выполняется сразу.
            await TryBuildCompatibilityReportAsync(userId, trip.AuthorId, ct);

            if (created is not null)
                await _notificationService.CreateAsync(trip.AuthorId, "request_created", "Новая заявка", $"Новая заявка на поход «{trip.Name}»", $"/trip/{trip.Id}", ct);

            return created is null ? null : MapToDto(created);
        }

        public async Task<ParticipationRequestDto?> GetByIdAsync(Guid id, Guid callerId, bool isAdmin, CancellationToken ct = default)
        {
            if (id == Guid.Empty)
                return null;

            var request = await _participationRequestRepository.GetByIdAsync(id, ct);
            if (request is null)
                return null;

            if (isAdmin || request.UserId == callerId)
                return MapToDto(request);

            var trip = await _tripRepository.GetByIdAsync(request.TripId, ct);
            return trip is not null && trip.AuthorId == callerId ? MapToDto(request) : null;
        }

        public async Task<IReadOnlyList<ParticipationRequestDto>> GetByTripIdAsync(Guid tripId, Guid callerId, CancellationToken ct = default)
        {
            if (tripId == Guid.Empty)
                return [];

            var trip = await _tripRepository.GetByIdAsync(tripId, ct);
            if (trip is null)
                return [];

            var requests = await _participationRequestRepository.GetByTripIdAsync(tripId, ct);
            var isOrganizer = trip.AuthorId == callerId;
            var result = new List<ParticipationRequestDto>(requests.Count);

            foreach (var request in requests)
            {
                // Остальным видны только принятые участники и собственная заявка (Р2 F1, Р3 1.3).
                if (!isOrganizer && request.Status != ParticipationRequestStatus.Approved && request.UserId != callerId)
                    continue;

                var dto = MapToDto(request);

                // Инициатору нужны процент совместимости и риски по кандидату (L2 шаг 2).
                if (isOrganizer)
                    await FillCompatibilityAsync(dto, callerId, request.UserId, ct);

                result.Add(dto);
            }

            return result;
        }

        public async Task<IReadOnlyList<ParticipationRequestDto>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        {
            if (userId == Guid.Empty)
                return [];

            var requests = await _participationRequestRepository.GetByUserIdAsync(userId, ct);
            return requests.Select(MapToDto).ToList();
        }

        public async Task DeleteAsync(Guid requestId, CancellationToken ct = default)
        {
            if (requestId == Guid.Empty)
                return;

            var request = await _participationRequestRepository.GetByIdAsync(requestId, ct);
            if (request is null)
                return;

            await _participationRequestRepository.DeleteAsync(request, ct);
        }

        public async Task<ServiceResult<ParticipationRequestDto>> ApproveAsync(Guid requestId, Guid organizerId, CancellationToken ct = default)
        {
            var request = requestId == Guid.Empty
                ? null
                : await _participationRequestRepository.GetByIdAsync(requestId, ct);
            if (request is null)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.NotFound);

            var trip = await _tripRepository.GetByIdAsync(request.TripId, ct);
            if (trip is null)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.NotFound);

            // Approve/Reject доступны только инициатору своих походов (Р2 F1).
            if (trip.AuthorId != organizerId)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Forbidden);

            // Принять можно только ожидающую заявку (Р7 табл. 1).
            if (request.Status != ParticipationRequestStatus.Pending)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Conflict);

            request.Status = ParticipationRequestStatus.Approved;
            var updated = await _participationRequestRepository.UpdateAsync(request, ct);

            await _notificationService.CreateAsync(request.UserId, "request_approved", "Заявка одобрена", $"Твоя заявка на поход «{trip.Name}» одобрена.", $"/trip/{trip.Id}", ct);

            return ServiceResult<ParticipationRequestDto>.Ok(MapToDto(updated ?? request));
        }

        public async Task<ServiceResult<ParticipationRequestDto>> RejectAsync(Guid requestId, Guid organizerId, CancellationToken ct = default)
        {
            var request = requestId == Guid.Empty
                ? null
                : await _participationRequestRepository.GetByIdAsync(requestId, ct);
            if (request is null)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.NotFound);

            var trip = await _tripRepository.GetByIdAsync(request.TripId, ct);
            if (trip is null)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.NotFound);

            if (trip.AuthorId != organizerId)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Forbidden);

            // Отклонить можно ожидающую или уже принятую заявку — во втором случае участник исключается из группы (Р7 табл. 1).
            if (request.Status is not (ParticipationRequestStatus.Pending or ParticipationRequestStatus.Approved))
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Conflict);

            request.Status = ParticipationRequestStatus.Rejected;
            var updated = await _participationRequestRepository.UpdateAsync(request, ct);

            await _notificationService.CreateAsync(request.UserId, "request_rejected", "Заявка отклонена", $"Твоя заявка на поход «{trip.Name}» отклонена.", $"/trip/{trip.Id}", ct);

            return ServiceResult<ParticipationRequestDto>.Ok(MapToDto(updated ?? request));
        }

        public async Task<ServiceResult<ParticipationRequestDto>> CancelAsync(Guid requestId, Guid userId, CancellationToken ct = default)
        {
            var request = requestId == Guid.Empty
                ? null
                : await _participationRequestRepository.GetByIdAsync(requestId, ct);
            if (request is null)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.NotFound);

            // Отменить можно только собственную заявку (Р2 F1).
            if (request.UserId != userId)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Forbidden);

            // Отмена доступна только до одобрения (Р7 2.2, Р7 2.3, Р2 T4).
            if (request.Status == ParticipationRequestStatus.Approved)
                return ServiceResult<ParticipationRequestDto>.Fail(ServiceError.Conflict);

            // Уже отменённая или отклонённая заявка не меняется.
            if (request.Status != ParticipationRequestStatus.Pending)
                return ServiceResult<ParticipationRequestDto>.Ok(MapToDto(request));

            request.Status = ParticipationRequestStatus.Canceled;
            var updated = await _participationRequestRepository.UpdateAsync(request, ct);
            return ServiceResult<ParticipationRequestDto>.Ok(MapToDto(updated ?? request));
        }

        private async Task FillCompatibilityAsync(ParticipationRequestDto dto, Guid organizerId, Guid candidateId, CancellationToken ct)
        {
            var candidateProfile = await _behavioralProfileRepository.GetByUserIdAsync(candidateId, ct);
            dto.HasBehavioralProfile = candidateProfile is not null;

            if (candidateProfile is null)
                return;

            var report = await _compatibilityReportService.GetByUsersIdAsync(organizerId, candidateId, ct)
                         ?? await _compatibilityReportService.CreateAsync(organizerId, candidateId, ct);
            if (report is null)
                return;

            dto.CompatibilityPercentage = report.CompatibilityPercentage;
            dto.RiskPoints = report.RiskPoints?.ToList();
            dto.MatchPoints = report.MatchPoints?.ToList();
        }

        private async Task TryBuildCompatibilityReportAsync(Guid candidateId, Guid organizerId, CancellationToken ct)
        {
            try
            {
                var report = await _compatibilityReportService.GetByUsersIdAsync(candidateId, organizerId, ct)
                             ?? await _compatibilityReportService.CreateAsync(candidateId, organizerId, ct);

                if (report is null)
                {
                    _logger.LogInformation(
                        "Compatibility report skipped for participation request: candidate {CandidateId} or organizer {OrganizerId} has no behavioral profile.",
                        candidateId,
                        organizerId);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Отчёт не должен мешать подаче заявки.
                _logger.LogError(ex, "Compatibility report failed for participation request (candidate {CandidateId}, organizer {OrganizerId}).", candidateId, organizerId);
            }
        }

        private static ParticipationRequestDto MapToDto(ParticipationRequest request)
        {
            return new ParticipationRequestDto
            {
                Id = request.Id,
                TripId = request.TripId,
                UserId = request.UserId,
                Status = request.Status,
                AppliedAt = request.AppliedAt,
                ApplicantComment = request.ApplicantComment,
                UserFullName = request.User?.FullName,
                UserName = request.User?.UserName,
                UserAvatarUrl = request.User?.AvatarUrl
            };
        }
    }
}
