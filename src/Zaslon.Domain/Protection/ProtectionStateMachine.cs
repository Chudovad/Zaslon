using Zaslon.Domain.Network;

namespace Zaslon.Domain.Protection;

/// <summary>Decides when protected programs must be frozen. Does no work itself and is not thread-safe.</summary>
public sealed class ProtectionStateMachine(ProtectionMode initialMode)
{
    private long _epoch;
    private bool _isSleeping;

    public ProtectionMode Mode { get; private set; } = initialMode;

    public ProtectionState State { get; private set; } = ProtectionState.Starting;

    public FreezeReason Reason { get; private set; } = FreezeReason.Checking;

    public NetworkProblem Problem { get; private set; }

    /// <summary>When the pause ends by itself. Null for a pause that lasts until restart.</summary>
    public DateTimeOffset? PausedUntil { get; private set; }

    public bool MustFreeze => Mode == ProtectionMode.Active && State != ProtectionState.Safe;

    /// <summary>Firewall rules are lifted together with freezing: otherwise a pause would not give network access.</summary>
    public bool MustFilter => Mode == ProtectionMode.Active;

    public TimeSpan GetCheckInterval(CheckIntervals intervals) =>
        State == ProtectionState.Safe ? intervals.WhenSafe : intervals.WhenUnsafe;

    public CheckTicket BeginCheck() => new(_epoch);

    /// <summary>Returns false for a result that says nothing about the present network.</summary>
    public bool CompleteCheck(CheckTicket ticket, NetworkProblem problem)
    {
        if (ticket.Epoch != _epoch || _isSleeping)
        {
            return false;
        }

        Problem = problem;
        (State, Reason) = problem == NetworkProblem.None
            ? (ProtectionState.Safe, FreezeReason.None)
            : (ProtectionState.Frozen, FreezeReason.NetworkProblem);
        return true;
    }

    public void OnNetworkChanged() => Invalidate();

    /// <summary>Checks already running used old settings, so their results are dropped.</summary>
    public void OnSettingsChanged() => _epoch++;

    public void OnSuspending()
    {
        _isSleeping = true;
        Invalidate();
    }

    public void OnResumed()
    {
        _isSleeping = false;
        Invalidate();
    }

    public void Pause(DateTimeOffset? until)
    {
        if (Mode is ProtectionMode.Active or ProtectionMode.Paused)
        {
            Mode = ProtectionMode.Paused;
            PausedUntil = until;
        }
    }

    /// <summary>Starts or resumes protection. Programs stay frozen until a new check succeeds.</summary>
    public void Activate()
    {
        if (Mode == ProtectionMode.Active)
        {
            return;
        }

        Mode = ProtectionMode.Active;
        PausedUntil = null;
        Restart();
    }

    public void TurnOff()
    {
        Mode = ProtectionMode.Off;
        PausedUntil = null;
    }

    /// <summary>Ends an expired pause.</summary>
    public void Tick(DateTimeOffset now)
    {
        if (Mode == ProtectionMode.Paused && PausedUntil <= now)
        {
            Activate();
        }
    }

    private void Restart()
    {
        Invalidate();
        State = ProtectionState.Starting;
    }

    private void Invalidate()
    {
        _epoch++;
        Problem = NetworkProblem.None;
        Reason = _isSleeping ? FreezeReason.Sleeping : FreezeReason.Checking;
        if (State == ProtectionState.Safe)
        {
            State = ProtectionState.Frozen;
        }
    }
}
