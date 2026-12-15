using System.ComponentModel.DataAnnotations;

namespace HikeConnect.Core.Dtos
{
    /// <summary>Редактирование своего профиля: отображаемое имя, био и ссылка на аватар (Р1 4.1, Р5 updateName/updateBio).</summary>
    public class UpdateUserProfileRequest
    {
        [Required]
        [MaxLength(128)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(2048)]
        public string? Bio { get; set; }

        [MaxLength(512)]
        public string? AvatarUrl { get; set; }
    }
}
