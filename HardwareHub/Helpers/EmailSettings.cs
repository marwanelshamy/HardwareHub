namespace HardwareHub.Helpers
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string AdminNotifyAddress { get; set; } = string.Empty;

        // When set, emails are written as .eml files to this folder instead of being sent (local dev and E2E tests)
        public string PickupDirectory { get; set; } = string.Empty;
    }
}