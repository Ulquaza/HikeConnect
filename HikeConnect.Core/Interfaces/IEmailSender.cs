namespace HikeConnect.Core.Interfaces
{
    /// <summary>Отправка Email-сообщений (Р2 F7, Р8 IEmailSender).</summary>
    public interface IEmailSender
    {
        Task SendAsync(string toEmail, string subject, string message, CancellationToken ct = default);
    }
}
