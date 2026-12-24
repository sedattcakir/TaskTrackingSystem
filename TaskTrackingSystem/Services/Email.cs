using System.Threading.Channels;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace TaskTrackingSystem.Services
{
    public record EmailMessage(string ToName, string ToAddress, string Subject, string Body);

    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "Görev Takip Sistemi";

        // Yalnızca yerel test sunucuları için kapatılır.
        public bool RequireTls { get; set; } = true;
    }

    public interface IEmailSender
    {
        Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
    }

    public class SmtpEmailSender(SmtpSettings settings) : IEmailSender
    {
        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
            mail.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
            mail.Subject = message.Subject;
            mail.Body = new TextPart("plain") { Text = message.Body };

            var security = !settings.RequireTls ? SecureSocketOptions.None
                : settings.Port == 465 ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            using var client = new SmtpClient { Timeout = 30_000 };
            await client.ConnectAsync(settings.Host, settings.Port, security, cancellationToken);
            if (!string.IsNullOrEmpty(settings.UserName))
                await client.AuthenticateAsync(settings.UserName, settings.Password, cancellationToken);
            await client.SendAsync(new SendRequest(mail), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
    }

    // SMTP tanımlı değilken kullanılır. İçerik gizli bağlantı taşıdığı için yalnızca geliştirme ortamında yazılır.
    public class LogEmailSender(IHostEnvironment environment, ILogger<LogEmailSender> logger) : IEmailSender
    {
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            if (environment.IsDevelopment())
                logger.LogInformation("SMTP tanımlı değil, e-posta gönderilmedi. İçerik:\n{Body}", message.Body);
            else
                logger.LogError("SMTP tanımlı değil, e-posta gönderilemedi: {Subject}", message.Subject);
            return Task.CompletedTask;
        }
    }

    // Gönderim arka planda yapılır: yanıt süresi, adresin kayıtlı olup olmadığını ele vermez.
    public class EmailQueue
    {
        private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(100);

        public ChannelReader<EmailMessage> Reader => _channel.Reader;

        public bool TryEnqueue(EmailMessage message) => _channel.Writer.TryWrite(message);
    }

    public class EmailWorker(EmailQueue queue, IEmailSender sender, ILogger<EmailWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await sender.SendAsync(message, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "E-posta gönderilemedi: {Subject}", message.Subject);
                }
            }
        }
    }
}
