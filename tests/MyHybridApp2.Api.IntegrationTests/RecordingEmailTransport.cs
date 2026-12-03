using System.Collections.Concurrent;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Infrastructure.Email;

namespace MyHybridApp2.Api.IntegrationTests;

/// <summary>
/// Stands in for SMTP at the process boundary. Messages still go through the real queue and dispatcher.
/// </summary>
internal sealed class RecordingEmailTransport : IEmailTransport
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();
    private int _failuresRemaining;

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    /// <summary>Makes the next <paramref name="count"/> send attempts throw, to exercise retries.</summary>
    public void FailNext(int count) => Interlocked.Exchange(ref _failuresRemaining, count);

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Interlocked.Decrement(ref _failuresRemaining) >= 0)
        {
            throw new InvalidOperationException("Simulated transport failure.");
        }

        Interlocked.Exchange(ref _failuresRemaining, 0);
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public async Task<EmailMessage> WaitForAsync(Func<EmailMessage, bool> predicate, TimeSpan timeout, CancellationToken ct)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutSource.CancelAfter(timeout);
        while (true)
        {
            var match = _sent.FirstOrDefault(predicate);
            if (match is not null)
            {
                return match;
            }

            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50), timeoutSource.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TimeoutException($"No matching email was sent within {timeout}.");
            }
        }
    }
}
