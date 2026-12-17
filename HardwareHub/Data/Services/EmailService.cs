using HardwareHub.Helpers;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net.Mail;

namespace HardwareHub.Data.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<bool> SendAsync(string toAddress, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_settings.SmtpHost) ||
                string.IsNullOrWhiteSpace(toAddress))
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

                using var client = new SmtpClient();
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

        public Task<bool> SendToAdminAsync(string subject, string htmlBody)
        {
            return SendAsync(_settings.AdminNotifyAddress, subject, htmlBody);
        }
    }
}