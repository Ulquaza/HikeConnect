using System.Net;
using System.Net.Mail;
using HikeConnect.Core.Interfaces;
using HikeConnect.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HikeConnect.Infrastructure.Email
{
    /// <summary>Отправка писем через SMTP (System.Net.Mail.SmtpClient). При выключенном/неполном конфиге ничего не делает.</summary>
    public sealed class SmtpEmailSender : IEmailSender
    {
        private const int TimeoutMilliseconds = 10000;

        private readonly SmtpSettings _settings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<SmtpSettings> options, ILogger<SmtpEmailSender> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toEmail, string subject, string message, CancellationToken ct = default)
        {
            if (!_settings.IsConfigured)
            {
                _logger.LogDebug("Email skipped: SMTP is not configured.");
                return;
            }

            if (string.IsNullOrWhiteSpace(toEmail))
                return;

            var fromName = string.IsNullOrWhiteSpace(_settings.FromName) ? _settings.FromEmail : _settings.FromName;

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(_settings.FromEmail, fromName),
                Subject = subject,
                Body = message,
                IsBodyHtml = false
            };
            mailMessage.To.Add(toEmail.Trim());

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                UseDefaultCredentials = false,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                EnableSsl = _settings.EnableSsl,
                Timeout = TimeoutMilliseconds
            };

            if (!string.IsNullOrWhiteSpace(_settings.UserName))
                client.Credentials = new NetworkCredential(_settings.UserName, _settings.Password ?? string.Empty);

            await client.SendMailAsync(mailMessage, ct);
        }
    }
}
