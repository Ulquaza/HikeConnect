namespace HikeConnect.Core.Entities
{
    public class ParticipationRequest
    {
        public Guid Id { get; set; }
        public Guid TripId { get; set; }
        public Guid UserId { get; set; }
        public ParticipationRequestStatus Status { get; set; }
        public DateTime AppliedAt { get; set; }

        /// <summary>Комментарий кандидата при подаче заявки (Р5, Р2 F4).</summary>
        public string? ApplicantComment { get; set; }

        public virtual Trip? Trip { get; set; }
        public virtual User? User { get; set; }
    }
}
