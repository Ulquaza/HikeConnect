using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Dtos
{
    public class ParticipationRequestDto
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public Guid UserId { get; set; }
        public ParticipationRequestStatus Status { get; set; }
        public DateTime AppliedAt { get; set; }
        public string? ApplicantComment { get; set; }
        public string? UserFullName { get; set; }
        public string? UserName { get; set; }
        public string? UserAvatarUrl { get; set; }

        /// <summary>
        /// Признак наличия поведенческого профиля у кандидата. Заполняется только для инициатора похода:
        /// null — данные не запрашивались, false — кандидат ещё не проходил опрос (Р2 2.2.2 шаг 2).
        /// </summary>
        public bool? HasBehavioralProfile { get; set; }

        /// <summary>Совместимость инициатора с кандидатом; заполняется только для инициатора похода (L2 шаг 2).</summary>
        public int? CompatibilityPercentage { get; set; }

        public IReadOnlyList<CompatibilityPoint>? RiskPoints { get; set; }
        public IReadOnlyList<CompatibilityPoint>? MatchPoints { get; set; }
    }
}
