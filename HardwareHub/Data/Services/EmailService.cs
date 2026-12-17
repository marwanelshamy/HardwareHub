using HardwareHub.Helpers;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HardwareHub.Data.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        private readonly IWebHostEnvironment _env;

        public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger, IWebHostEnvironment env)
        {
            _settings = settings.Value;
            _logger = logger;
            _env = env;
        }

        public async Task<bool> SendAsync(string toAddress, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(toAddress))
            {
                _logger.LogWarning("Email not sent: recipient is empty.");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(_settings.PickupDirectory))
                return await WriteToPickupAsync(toAddress, subject, htmlBody);

            if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
            {
                _logger.LogWarning("Email not sent: SMTP host or recipient is empty.");
                return false;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
                message.To.Add(MailboxAddress.Parse(toAddress));
                message.Subject = subject;
                message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

                // Short timeout: a blocked SMTP port must not hang checkout (the order is already saved)
                using var client = new SmtpClient { Timeout = 15000 };
                await client.ConnectAsync(
                    _settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.Auto);

                if (!string.IsNullOrWhiteSpace(_settings.SmtpUser))
                    await client.AuthenticateAsync(_settings.SmtpUser, _settings.SmtpPassword);

                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To}", toAddress);
                return false;
            }
        }

        private async Task<bool> WriteToPickupAsync(string toAddress, string subject, string htmlBody)
        {
            try
            {
                var dir = Path.IsPathRooted(_settings.PickupDirectory)
                    ? _settings.PickupDirectory
                    : Path.Combine(_env.ContentRootPath, _settings.PickupDirectory);
                Directory.CreateDirectory(dir);

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.FromName, string.IsNullOrWhiteSpace(_settings.FromAddress) ? "noreply@hardwarehub.local" : _settings.FromAddress));
                message.To.Add(MailboxAddress.Parse(toAddress));
                message.Subject = subject;
                message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

                var file = Path.Combine(dir, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml");
                await message.WriteToAsync(file);
                _logger.LogInformation("Email to {To} written to {File}", toAddress, file);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write email to pickup folder");
                return false;
            }
        }

        public Task<bool> SendToAdminAsync(string subject, string htmlBody)
        {
            return SendAsync(_settings.AdminNotifyAddress, subject, htmlBody);
        }
    }
}