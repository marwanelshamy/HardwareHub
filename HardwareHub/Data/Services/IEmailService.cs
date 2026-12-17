namespace HardwareHub.Data.Services
{
    public interface IEmailService
    {
        Task<bool> SendAsync(string toAddress, string subject, string htmlBody);
        Task<bool> SendToAdminAsync(string subject, string htmlBody);
    }
}