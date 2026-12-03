using System.Net;
using System.Net.Mail;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyHybridApp2.Application.Abstractions;

namespace MyHybridApp2.Infrastructure.Email;

/// <summary>In-process queue between request handlers and the delivery worker.</summary>
/// <remarks>Messages still queued when the process stops are lost. A durable outbox can replace this later.</remarks>
internal sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(capacity: 1000) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

    public ChannelWriter<EmailMessage> Writer => _channel.Writer;

    public ChannelReader<EmailMessage> Reader => _channel.Reader;
}

internal sealed class QueuedEmailSender(EmailQueue queue) : IEmailSender
{
    public ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        return queue.Writer.WriteAsync(message, cancellationToken);
    }
}

/// <summary>Sends one message. Replace this to switch email providers, for example to a provider's HTTP API.</summary>
internal interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

internal sealed class SmtpEmailTransport(IOptions<EmailOptions> options) : IEmailTransport
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var mail = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = message.Subject,
            Body = message.TextBody,
            IsBodyHtml = false
        };
        mail.To.Add(message.To);

        // SmtpClient is not thread-safe, so each message gets its own client.
        using var client = new SmtpClient(settings.Smtp.Host, settings.Smtp.Port)
        {
            EnableSsl = settings.Smtp.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = settings.Smtp.TimeoutSeconds * 1000
        };
        if (!string.IsNullOrEmpty(settings.Smtp.Username))
        {
            client.Credentials = new NetworkCredential(settings.Smtp.Username, settings.Smtp.Password);
        }

        await client.SendMailAsync(mail, cancellationToken);
    }
}

/// <summary>Delivers queued email with a few retries. Logs never include the recipient or the body.</summary>
internal sealed partial class EmailDispatcher(
    EmailQueue queue,
    IEmailTransport transport,
    TimeProvider timeProvider,
    ILogger<EmailDispatcher> logger) : BackgroundService
{
    internal static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
            {
                await DeliverAsync(message, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
    }

    private async Task DeliverAsync(EmailMessage message, CancellationToken stoppingToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await transport.SendAsync(message, stoppingToken);
                LogDelivered(logger, message.Category, attempt);
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Exception messages can contain the recipient address, so only the type and SMTP status are logged.
                var status = exception is SmtpException smtp ? smtp.StatusCode.ToString() : "n/a";
                if (attempt > RetryDelays.Length)
                {
                    LogDeliveryFailed(logger, message.Category, attempt, exception.GetType().Name, status);
                    return;
                }

                LogDeliveryRetrying(logger, message.Category, attempt, exception.GetType().Name, status);
                await Task.Delay(RetryDelays[attempt - 1], timeProvider, stoppingToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email delivered (category {Category}, attempt {Attempt})")]
    private static partial void LogDelivered(ILogger logger, string category, int attempt);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Email delivery attempt {Attempt} failed (category {Category}, error {ErrorType}, SMTP status {SmtpStatus}); retrying")]
    private static partial void LogDeliveryRetrying(ILogger logger, string category, int attempt, string errorType, string smtpStatus);

    [LoggerMessage(Level = LogLevel.Error,
        Message = "Email delivery failed after {Attempt} attempts (category {Category}, error {ErrorType}, SMTP status {SmtpStatus})")]
    private static partial void LogDeliveryFailed(ILogger logger, string category, int attempt, string errorType, string smtpStatus);
}
