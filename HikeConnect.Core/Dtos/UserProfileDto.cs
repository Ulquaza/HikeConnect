using HikeConnect.Core.Entities;

namespace HikeConnect.Core.Dtos
{
    /// <summary>Публичные сведения профиля (Р5: id, email, userName, fullName, avatar, bio, registeredAt).</summary>
    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime RegisteredAt { get; set; }

        public static UserProfileDto From(User user)
        {
            ArgumentNullException.ThrowIfNull(user);

            return new UserProfileDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                FullName = user.FullName,
                Bio = user.Bio,
                AvatarUrl = user.AvatarUrl,
                RegisteredAt = user.RegisteredAt
            };
        }
    }
}
