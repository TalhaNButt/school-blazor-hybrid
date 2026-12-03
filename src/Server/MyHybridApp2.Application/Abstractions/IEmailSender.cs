namespace MyHybridApp2.Application.Abstractions;

/// <summary>
/// Queues an email for background delivery. Callers return as soon as the message is queued. That keeps response
/// times the same whether or not an email is sent, which matters for account-enumeration protection.
/// </summary>
public interface IEmailSender
{
    ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <param name="To">Recipient address.</param>
/// <param name="Subject">Subject line.</param>
/// <param name="TextBody">Plain-text body. May contain one-time codes, so it is never logged.</param>
/// <param name="Category">Short non-sensitive label used in logs, for example "invitation" or "password-reset".</param>
public sealed record EmailMessage(string To, string Subject, string TextBody, string Category);
