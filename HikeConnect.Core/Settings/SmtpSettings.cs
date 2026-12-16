namespace HikeConnect.Core.Settings
{
    /// <summary>Настройки SMTP для Email-канала уведомлений (Р2 F7, Р8 1.3/2.2). Секция <c>Smtp</c>.</summary>
    public sealed class SmtpSettings
    {
        public const string SectionName = "Smtp";

        public bool Enabled { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = "HikeConnect";
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public bool EnableSsl { get; set; } = true;

        public bool IsConfigured =>
            Enabled
            && !string.IsNullOrWhiteSpace(Host)
            && !string.IsNullOrWhiteSpace(FromEmail);
    }
}
