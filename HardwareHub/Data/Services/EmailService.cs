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

        private readonly EmailQueue _queue;

        public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger, IWebHostEnvironment env, EmailQueue queue)
        {
            _settings = settings.Value;
            _logger = logger;
            _env = env;
            _queue = queue;
        }

        // Callers (checkout, admin) never wait for the mail server: the message is queued and
        // EmailBackgroundSender delivers it, with retries. Returns false only if it can't be queued.
        public Task<bool> SendAsync(string toAddress, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(toAddress))
            {
                _logger.LogWarning("Email not queued: recipient is empty.");
                return Task.FromResult(false);
            }
            return Task.FromResult(_queue.Writer.TryWrite(new QueuedEmail(toAddress, subject, htmlBody)));
        }

        public async Task<bool> DeliverAsync(string toAddress, string subject, string htmlBody)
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
                // Gmail only sends as the signed-in account: use it as From, and keep any
                // other configured address as Reply-To so answers still reach it
                var from = string.IsNullOrWhiteSpace(_settings.SmtpUser) ? _settings.FromAddress : _settings.SmtpUser;
                message.From.Add(new MailboxAddress(_settings.FromName, from));
                if (!string.IsNullOrWhiteSpace(_settings.FromAddress) && !_settings.FromAddress.Equals(from, StringComparison.OrdinalIgnoreCase))
                    message.ReplyTo.Add(MailboxAddress.Parse(_settings.FromAddress));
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

                _logger.LogInformation("Email \"{Subject}\" sent to {To}", subject, toAddress);
                return true;
            }
            catch (Exception ex) when (ex is MailKit.Security.AuthenticationException || ex.Message.Contains("5.7.8"))
            {
                _logger.LogError(ex, "Gmail refused the login for {User}. Email:SmtpPassword must be a Gmail App Password (Google Account > Security > App passwords), not the normal password.", _settings.SmtpUser);
                return false;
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