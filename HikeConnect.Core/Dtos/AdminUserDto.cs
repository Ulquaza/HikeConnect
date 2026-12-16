namespace HikeConnect.Core.Dtos
{
    public class AdminUserDto
    {
        public Guid Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime RegisteredAt { get; set; }
        public IReadOnlyList<string> Roles { get; set; } = [];
    }
}
