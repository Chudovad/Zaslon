using Kordon.Domain.Network;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.Application.Checks;

/// <summary>Runs checks in the background one at a time. Not thread-safe.</summary>
public sealed class CheckScheduler(NetworkChecker checker, TimeProvider timeProvider) : IDisposable
{
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromSeconds(15);

    private readonly CancellationTokenSource _disposal = new();
    private (CheckTicket Ticket, Task<NetworkObservation> Task)? _running;
    private DateTimeOffset _nextCheckAt;

    /// <summary>Makes a check due. A check already running on the old network is abandoned.</summary>
    public void RequestNow()
    {
        _running = null;
        _nextCheckAt = timeProvider.GetUtcNow();
    }

    public void ScheduleNext(TimeSpan interval) => _nextCheckAt = timeProvider.GetUtcNow() + interval;

    /// <summary>Returns the started task, or null when no check is due.</summary>
    public Task? StartIfDue(CheckTicket ticket, KordonSettings settings, bool askProtectedServices)
    {
        if (_running is not null || timeProvider.GetUtcNow() < _nextCheckAt)
        {
            return null;
        }

        var task = RunAsync(settings, askProtectedServices);
        _running = (ticket, task);
        return task;
    }

    public bool TryTakeResult(out CheckTicket ticket, out NetworkObservation observation)
    {
        (ticket, observation) = (default, new NetworkObservation());
        if (_running is not { Task.IsCompleted: true } finished)
        {
            return false;
        }

        _running = null;
        ticket = finished.Ticket;
        observation = finished.Task.Result;
        return true;
    }

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    /// <summary>A failed or stuck check is a check without answers, which is never safe.</summary>
    private async Task<NetworkObservation> RunAsync(KordonSettings settings, bool askProtectedServices)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_disposal.Token);
        timeout.CancelAfter(MaximumDuration);
        try
        {
            return await checker.CheckAsync(settings, askProtectedServices, timeout.Token)
                .WaitAsync(MaximumDuration, timeProvider, CancellationToken.None);
        }
        catch (Exception)
        {
            return new NetworkObservation();
        }
    }
}
