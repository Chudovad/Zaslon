using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>
/// Notices that the computer has slept: one clock of the kernel runs on during sleep, the other stands still,
/// so the gap between them grows by the time slept. Notifications of sleep itself need a run loop of IOKit.
/// </summary>
internal sealed class WakeDetector : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    /// <summary>Shorter gaps come from the clocks themselves, not from sleep.</summary>
    private static readonly TimeSpan MinimumSleep = TimeSpan.FromSeconds(2);

    private readonly Timer _timer;
    private TimeSpan _slept = ReadSlept();

    public WakeDetector() => _timer = new Timer(_ => Check(), null, Interval, Interval);

    public event Action? Resumed;

    public void Dispose() => _timer.Dispose();

    private static TimeSpan ReadSlept()
    {
        var total = LibSystem.GetClockNanoseconds(LibSystem.ClockMonotonicRaw);
        var awake = LibSystem.GetClockNanoseconds(LibSystem.ClockUptimeRaw);
        return TimeSpan.FromTicks((long)(total - awake) / 100);
    }

    private void Check()
    {
        var slept = ReadSlept();
        var hasSlept = slept - _slept >= MinimumSleep;
        _slept = slept;
        if (hasSlept)
        {
            Resumed?.Invoke();
        }
    }
}
