using System.ComponentModel.DataAnnotations;

namespace HikeConnect.Core.Dtos
{
    /// <summary>Тело запроса на подачу заявки в поход.</summary>
    public class CreateParticipationRequestRequest
    {
        [MaxLength(1024)]
        public string? ApplicantComment { get; set; }
    }
}
