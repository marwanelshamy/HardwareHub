using System.Threading.Channels;

namespace HardwareHub.Data.Services
{
    public record QueuedEmail(string To, string Subject, string HtmlBody);

    // In-memory outbox shared by the request side (EmailService) and the sender below
    public class EmailQueue
    {
        private readonly Channel<QueuedEmail> _channel = Channel.CreateBounded<QueuedEmail>(
            new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });
        public ChannelWriter<QueuedEmail> Writer => _channel.Writer;
        public ChannelReader<QueuedEmail> Reader => _channel.Reader;
    }

    // Sends queued emails one by one; a failed send is retried twice (after 10 s and 60 s)
    public class EmailBackgroundSender : BackgroundService
    {
        private readonly EmailQueue _queue;
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<EmailBackgroundSender> _logger;

        public EmailBackgroundSender(EmailQueue queue, IServiceScopeFactory scopes, ILogger<EmailBackgroundSender> logger)
        {
            _queue = queue;
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var mail in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                var delays = new[] { TimeSpan.Zero, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(60) };
                foreach (var delay in delays)
                {
                    if (delay > TimeSpan.Zero) await Task.Delay(delay, stoppingToken);
                    using var scope = _scopes.CreateScope();
                    var email = scope.ServiceProvider.GetRequiredService<EmailService>();
                    if (await email.DeliverAsync(mail.To, mail.Subject, mail.HtmlBody)) break;
                    if (delay == delays[^1])
                        _logger.LogError("Gave up sending \"{Subject}\" to {To} after 3 tries", mail.Subject, mail.To);
                }
            }
        }
    }
}
