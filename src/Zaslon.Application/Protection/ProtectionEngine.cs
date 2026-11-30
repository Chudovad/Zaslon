using Zaslon.Application.Abstractions;
using Zaslon.Application.Checks;
using Zaslon.Domain.Journal;
using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Protection;

/// <summary>Connects network checks, the state machine and the guard of programs. Not thread-safe.</summary>
public sealed class ProtectionEngine(
    ProgramGuard guard,
    FirewallSynchronizer firewall,
    CheckScheduler checks,
    INetworkEnvironment environment,
    ISettingsStore settingsStore,
    IRuntimeStateStore runtimeStore,
    IBootIdentity bootIdentity,
    IEventJournal journal,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan MaximumSleepTransition = TimeSpan.FromMinutes(1);

    private ProtectionStateMachine _machine = new(ProtectionMode.NotConfigured);
    private NetworkObservation _observation = new();
    private RuntimeState _runtime = new();
    private string? _fingerprint;
    private DateTimeOffset? _sleepingSince;
    private string? _reportedFirewallError;

    public ZaslonSettings Settings { get; private set; } = new();

    /// <summary>The check that is running, so that the caller can wake up when it ends.</summary>
    public Task? RunningCheck { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Settings = (await settingsStore.LoadAsync(cancellationToken)).Normalize();
        _runtime = await runtimeStore.LoadAsync(cancellationToken);
        _machine = new ProtectionStateMachine(GetInitialMode());

        guard.Configure(Settings, _runtime.KnownExecutables);
        await guard.RecoverAsync(cancellationToken);
        journal.Write(JournalLevel.Information, JournalTexts.Started(_machine.Mode));
        await StepAsync(cancellationToken);
    }

    /// <summary>Called several times a second and after every event.</summary>
    public async Task StepAsync(CancellationToken cancellationToken)
    {
        EndExpiredPause();
        NoticeMissedAwakening();
        NoticeNetworkChange();
        ApplyCheckResult();
        await guard.EnforceAsync(_machine.MustFreeze, _machine.MustFilter, cancellationToken);
        await SaveKnownExecutablesAsync(cancellationToken);
        ReportFirewallError();
        StartCheck();
    }

    public Task SuspendAsync(CancellationToken cancellationToken)
    {
        _sleepingSince = timeProvider.GetUtcNow();
        _machine.OnSuspending();
        journal.Write(JournalLevel.Information, JournalTexts.Sleeping);
        return StepAsync(cancellationToken);
    }

    public Task ResumeAsync(CancellationToken cancellationToken)
    {
        WakeUp();
        return StepAsync(cancellationToken);
    }

    public async Task UpdateSettingsAsync(ZaslonSettings settings, CancellationToken cancellationToken)
    {
        var wasConfirmed = Settings.IsConfirmed;
        Settings = settings.Normalize();
        await settingsStore.SaveAsync(Settings, cancellationToken);

        guard.Configure(Settings, []);
        _machine.OnSettingsChanged();
        if (!wasConfirmed && Settings.IsConfirmed)
        {
            await ActivateAsync(cancellationToken);
        }

        checks.RequestNow();
        journal.Write(JournalLevel.Information, JournalTexts.SettingsChanged);
        await StepAsync(cancellationToken);
    }

    /// <param name="duration">Null pauses until restart.</param>
    public Task PauseAsync(TimeSpan? duration, CancellationToken cancellationToken)
    {
        if (_machine.Mode is not (ProtectionMode.Active or ProtectionMode.Paused))
        {
            return Task.CompletedTask;
        }

        _machine.Pause(timeProvider.GetUtcNow() + duration);
        journal.Write(JournalLevel.Warning, JournalTexts.Paused(duration));
        return StepAsync(cancellationToken);
    }

    public async Task ActivateAsync(CancellationToken cancellationToken)
    {
        if (!Settings.IsConfirmed || _machine.Mode == ProtectionMode.Active)
        {
            return;
        }

        await SaveRuntimeAsync(_runtime with { OffBootId = null }, cancellationToken);
        _machine.Activate();
        checks.RequestNow();
        journal.Write(JournalLevel.Information, JournalTexts.Activated);
        await StepAsync(cancellationToken);
    }

    /// <summary>Resumes programs and removes rules until the app starts again or the system restarts.</summary>
    public async Task TurnOffAsync(CancellationToken cancellationToken)
    {
        await SaveRuntimeAsync(_runtime with { OffBootId = bootIdentity.GetBootId() }, cancellationToken);
        _machine.TurnOff();
        journal.Write(JournalLevel.Warning, JournalTexts.TurnedOff);
        await StepAsync(cancellationToken);
    }

    public Task CheckNowAsync(CancellationToken cancellationToken)
    {
        checks.RequestNow();
        return StepAsync(cancellationToken);
    }

    public void OnInstalledProgramsChanged() => firewall.FindInstalled();

    public ProtectionStatus GetStatus() => new()
    {
        Mode = _machine.Mode,
        State = _machine.State,
        Reason = _machine.Reason,
        Problem = _machine.Problem,
        PausedUntil = _machine.PausedUntil,
        V4Address = _observation.V4.Address?.ToString(),
        V4Country = _observation.V4.Country,
        V6Address = _observation.V6.Address?.ToString(),
        V6Country = _observation.V6.Country,
        Services = [.. _observation.Services.Select(JournalTexts.Describe)],
        FrozenProcessCount = guard.FrozenCount,
        RunningPrograms = guard.RunningPrograms,
        FirewallError = firewall.Error,
    };

    private ProtectionMode GetInitialMode()
    {
        if (!Settings.IsConfirmed)
        {
            return ProtectionMode.NotConfigured;
        }

        var isOff = _runtime.OffBootId is not null && _runtime.OffBootId == bootIdentity.GetBootId();
        return isOff ? ProtectionMode.Off : ProtectionMode.Active;
    }

    private void EndExpiredPause()
    {
        var wasPaused = _machine.Mode == ProtectionMode.Paused;
        _machine.Tick(timeProvider.GetUtcNow());
        if (wasPaused && _machine.Mode == ProtectionMode.Active)
        {
            checks.RequestNow();
            journal.Write(JournalLevel.Information, JournalTexts.PauseEnded);
        }
    }

    /// <summary>A sleep may be cancelled without a notification.</summary>
    private void NoticeMissedAwakening()
    {
        if (_sleepingSince + MaximumSleepTransition < timeProvider.GetUtcNow())
        {
            WakeUp();
        }
    }

    private void WakeUp()
    {
        _sleepingSince = null;
        _machine.OnResumed();
        checks.RequestNow();
        journal.Write(JournalLevel.Information, JournalTexts.Awake);
    }

    private void NoticeNetworkChange()
    {
        var fingerprint = environment.GetFingerprint();
        if (_fingerprint is not null && fingerprint != _fingerprint)
        {
            _machine.OnNetworkChanged();
            checks.RequestNow();
            journal.Write(JournalLevel.Information, JournalTexts.NetworkChanged);
        }

        _fingerprint = fingerprint;
    }

    private void ApplyCheckResult()
    {
        if (!checks.TryTakeResult(out var ticket, out var observation))
        {
            return;
        }

        RunningCheck = null;
        var previous = (_machine.State, _machine.Problem);
        var problem = Settings.GetNetworkPolicy().Evaluate(observation);
        if (!_machine.CompleteCheck(ticket, problem))
        {
            checks.RequestNow();
            return;
        }

        _observation = observation;
        checks.ScheduleNext(_machine.GetCheckInterval(Settings.GetIntervals()));
        if (_machine.Mode == ProtectionMode.Active && previous != (_machine.State, _machine.Problem))
        {
            ReportVerdict(problem);
        }
    }

    private void ReportVerdict(NetworkProblem problem)
    {
        var level = problem == NetworkProblem.None ? JournalLevel.Information : JournalLevel.Warning;
        journal.Write(level, JournalTexts.Verdict(problem, _observation));
    }

    /// <summary>Protected services are asked only while protection is active: a pause may mean there is no VPN.</summary>
    private void StartCheck()
    {
        if (_machine.Mode == ProtectionMode.Off)
        {
            return;
        }

        var askServices = _machine.Mode == ProtectionMode.Active;
        RunningCheck = checks.StartIfDue(_machine.BeginCheck(), Settings, askServices) ?? RunningCheck;
    }

    private Task SaveKnownExecutablesAsync(CancellationToken cancellationToken) =>
        _runtime.KnownExecutables.ToHashSet().SetEquals(firewall.Executables)
            ? Task.CompletedTask
            : SaveRuntimeAsync(_runtime with { KnownExecutables = [.. firewall.Executables] }, cancellationToken);

    private Task SaveRuntimeAsync(RuntimeState state, CancellationToken cancellationToken)
    {
        _runtime = state;
        return runtimeStore.SaveAsync(state, cancellationToken);
    }

    private void ReportFirewallError()
    {
        if (firewall.Error is { } error && error != _reportedFirewallError)
        {
            journal.Write(JournalLevel.Error, JournalTexts.FirewallFailed(error));
        }

        _reportedFirewallError = firewall.Error;
    }
}
