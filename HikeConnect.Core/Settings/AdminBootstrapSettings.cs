namespace HikeConnect.Core.Settings
{
    /// <summary>
    /// Первый администратор создаётся при старте API из переменных окружения (секция <c>Admin</c>).
    /// Если параметры не заданы, bootstrap пропускается.
    /// </summary>
    public sealed class AdminBootstrapSettings
    {
        public const string SectionName = "Admin";

        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Email)
            && !string.IsNullOrWhiteSpace(UserName)
            && !string.IsNullOrWhiteSpace(Password);
    }
}
