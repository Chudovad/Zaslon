using Microsoft.Extensions.Time.Testing;
using Zaslon.Application.Checks;
using Zaslon.Application.Freezing;
using Zaslon.Application.Protection;
using Zaslon.Application.Tests.Fakes;
using Zaslon.Application.Tests.Freezing;
using Zaslon.Domain.Network;
using Zaslon.Domain.Processes;
using Zaslon.Domain.Programs;
using Zaslon.Domain.Protection;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Tests.Protection;

public sealed class ProtectionEngineTests
{
    private const string AppPath = @"C:\app\app.exe";
    private const string NewAppPath = @"C:\app2\app.exe";

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeNetwork _network = new();
    private readonly FakeFirewall _firewall = new();
    private readonly FakeEventJournal _journal = new();
    private readonly FakeStore _store = new();
    private readonly FakeSuspender _suspender = new(suspensionsAddUp: true);
    private readonly FakeJournal _freezeJournal = new();
    private readonly FakeProcesses _processes;
    private readonly ProcessInfo _app;
    private readonly ProcessInfo _child;
    private readonly ProcessInfo _other;

    public ProtectionEngineTests()
    {
        _processes = new FakeProcesses(_suspender);
        _app = _processes.Start(10, AppPath);
        _child = _processes.Start(11, @"C:\git\git.exe", parentPid: 10);
        _other = _processes.Start(20, @"C:\git\git.exe");
        _store.Settings = CreateSettings();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Programs_are_frozen_until_the_first_check_succeeds()
    {
        var engine = CreateEngine();
        await engine.StartAsync(Token);
        AssertFrozen(true);

        await FinishCheckAsync(engine);

        AssertFrozen(false);
        Assert.Equal(ProtectionState.Safe, engine.GetStatus().State);
    }

    [Fact]
    public async Task Only_the_protected_executable_is_filtered()
    {
        await StartSafeAsync();

        Assert.Equal([AppPath], _firewall.Policy!.ExecutablePaths);
    }

    [Fact]
    public async Task Network_change_freezes_in_the_same_step()
    {
        var engine = await StartSafeAsync();

        _network.Fingerprint = "cafe";
        await engine.StepAsync(Token);
        AssertFrozen(true);

        await FinishCheckAsync(engine);
        AssertFrozen(false);
    }

    [Fact]
    public async Task Check_of_the_old_network_does_not_release_programs()
    {
        var engine = await StartSafeAsync();
        _network.Delay = new TaskCompletionSource();
        await StartDueCheckAsync(engine, seconds: 5);
        var oldCheck = engine.RunningCheck!;
        var oldDelay = _network.Delay;

        _network.Fingerprint = "cafe";
        _network.Address = FakeNetwork.ForbiddenAddress;
        _network.Delay = new TaskCompletionSource();
        await engine.StepAsync(Token);
        _network.Delay = null;
        oldDelay.SetResult();
        await oldCheck;
        await engine.StepAsync(Token);

        AssertFrozen(true);
    }

    [Fact]
    public async Task Forbidden_address_freezes_at_the_next_check_and_recovery_is_checked_sooner()
    {
        var engine = await StartSafeAsync();
        _network.Address = FakeNetwork.ForbiddenAddress;

        await StartDueCheckAsync(engine, seconds: 5);
        await FinishCheckAsync(engine);
        AssertFrozen(true);
        Assert.Equal(NetworkProblem.AddressNotAllowed, engine.GetStatus().Problem);

        _network.Address = FakeNetwork.AllowedAddress;
        await StartDueCheckAsync(engine, seconds: 2);
        await FinishCheckAsync(engine);
        AssertFrozen(false);
    }

    [Fact]
    public async Task Forbidden_address_seen_by_a_service_freezes()
    {
        var engine = await StartSafeAsync();
        _network.AddressSeenByServices = FakeNetwork.ForbiddenAddress;

        await StartDueCheckAsync(engine, seconds: 5);
        await FinishCheckAsync(engine);

        AssertFrozen(true);
    }

    [Fact]
    public async Task Services_are_not_asked_from_a_forbidden_address()
    {
        _network.Address = FakeNetwork.ForbiddenAddress;
        var engine = CreateEngine();
        await engine.StartAsync(Token);
        await FinishCheckAsync(engine);

        Assert.Equal(0, _network.ServiceRequests);
    }

    [Fact]
    public async Task Services_are_not_asked_during_a_pause()
    {
        var engine = await StartSafeAsync();
        var requests = _network.ServiceRequests;

        await engine.PauseAsync(TimeSpan.FromMinutes(15), Token);
        await StartDueCheckAsync(engine, seconds: 5);
        await FinishCheckAsync(engine);

        Assert.Equal(requests, _network.ServiceRequests);
    }

    [Fact]
    public async Task Offline_freezes()
    {
        _network.Address = null;
        var engine = CreateEngine();
        await engine.StartAsync(Token);
        await FinishCheckAsync(engine);

        AssertFrozen(true);
        Assert.Equal(NetworkProblem.Offline, engine.GetStatus().Problem);
    }

    [Fact]
    public async Task Process_started_during_a_freeze_is_frozen()
    {
        _network.Address = null;
        var engine = CreateEngine();
        await engine.StartAsync(Token);

        var late = _processes.Start(12, @"C:\node\node.exe", parentPid: 11);
        await engine.StepAsync(Token);

        Assert.True(_processes.IsFrozen(late));
    }

    [Fact]
    public async Task New_version_is_filtered_in_the_step_that_notices_it()
    {
        var engine = await StartSafeAsync();
        var updated = _processes.Start(30, NewAppPath);

        await engine.StepAsync(Token);

        Assert.Contains(NewAppPath, _firewall.Policy!.ExecutablePaths);
        Assert.False(_processes.IsFrozen(updated));
        Assert.Contains(NewAppPath, _store.Runtime.KnownExecutables);
    }

    [Fact]
    public async Task New_version_is_held_until_the_filter_can_be_applied()
    {
        var engine = await StartSafeAsync();
        _firewall.IsBroken = true;
        var updated = _processes.Start(30, NewAppPath);

        await engine.StepAsync(Token);
        Assert.True(_processes.IsFrozen(updated));
        Assert.Equal("broken", engine.GetStatus().FirewallError);

        _firewall.IsBroken = false;
        await engine.StepAsync(Token);
        Assert.False(_processes.IsFrozen(updated));
        Assert.Null(engine.GetStatus().FirewallError);
    }

    [Fact]
    public async Task Installed_version_is_filtered_before_its_first_start()
    {
        _firewall.Installed.Add(NewAppPath);
        await StartSafeAsync();

        Assert.Contains(NewAppPath, _firewall.Policy!.ExecutablePaths);
    }

    [Fact]
    public async Task Unchanged_rules_are_not_applied_again()
    {
        var engine = await StartSafeAsync();
        var changes = _firewall.Changes;
        await engine.StepAsync(Token);

        Assert.Equal(changes, _firewall.Changes);
    }

    [Fact]
    public async Task Missing_adapter_freezes_and_loses_its_permission()
    {
        var adapter = new NetworkAdapter(Guid.NewGuid().ToString(), "VPN", "Tunnel", IsUp: true, InstanceId: 1);
        _network.Adapters.Add(adapter);
        _store.Settings = CreateSettings() with { Adapters = [new SelectedAdapter(adapter.Id, adapter.Name, adapter.Description)] };
        var engine = await StartSafeAsync();
        Assert.Equal([adapter.Id], _firewall.Policy!.AdapterIds);

        _network.Adapters.Clear();
        await StartDueCheckAsync(engine, seconds: 5);
        await FinishCheckAsync(engine);

        AssertFrozen(true);
        Assert.Empty(_firewall.Policy!.AdapterIds);
        Assert.Equal(NetworkProblem.AdapterMissing, engine.GetStatus().Problem);
    }

    [Fact]
    public async Task Recreated_adapter_is_permitted_by_its_new_id()
    {
        var recreated = new NetworkAdapter(Guid.NewGuid().ToString(), "VPN", "Tunnel", IsUp: true, InstanceId: 2);
        _network.Adapters.Add(recreated);
        _store.Settings = CreateSettings() with { Adapters = [new SelectedAdapter(Guid.NewGuid().ToString(), "VPN", "Tunnel")] };
        await StartSafeAsync();

        Assert.Equal([recreated.Id], _firewall.Policy!.AdapterIds);
    }

    [Fact]
    public async Task Pause_releases_everything_and_ends_frozen()
    {
        _network.Address = FakeNetwork.ForbiddenAddress;
        var engine = CreateEngine();
        await engine.StartAsync(Token);

        await engine.PauseAsync(TimeSpan.FromMinutes(15), Token);
        AssertFrozen(false);
        Assert.Null(_firewall.Policy);

        _time.Advance(TimeSpan.FromMinutes(15));
        await engine.StepAsync(Token);
        AssertFrozen(true);
        Assert.NotNull(_firewall.Policy);
    }

    [Fact]
    public async Task Turning_off_lasts_until_the_next_boot()
    {
        await (await StartSafeAsync()).TurnOffAsync(Token);
        Assert.Null(_firewall.Policy);

        var restarted = CreateEngine();
        await restarted.StartAsync(Token);
        Assert.Equal(ProtectionMode.Off, restarted.GetStatus().Mode);

        _store.BootId = "boot-2";
        var rebooted = CreateEngine();
        await rebooted.StartAsync(Token);
        Assert.Equal(ProtectionMode.Active, rebooted.GetStatus().Mode);
        AssertFrozen(true);
    }

    [Fact]
    public async Task Unknown_boot_never_keeps_protection_off()
    {
        _store.BootId = null;
        await (await StartSafeAsync()).TurnOffAsync(Token);

        var restarted = CreateEngine();
        await restarted.StartAsync(Token);

        Assert.Equal(ProtectionMode.Active, restarted.GetStatus().Mode);
    }

    [Fact]
    public async Task Opening_the_app_turns_protection_on()
    {
        var engine = await StartSafeAsync();
        await engine.TurnOffAsync(Token);
        await engine.ActivateAsync(Token);

        AssertFrozen(true);
        Assert.Null(_store.Runtime.OffBootId);
    }

    [Fact]
    public async Task Crash_leaves_programs_frozen_and_the_next_run_adopts_them()
    {
        _network.Address = null;
        await CreateEngine().StartAsync(Token);
        AssertFrozen(true);

        _network.Address = FakeNetwork.AllowedAddress;
        var restarted = CreateEngine();
        await restarted.StartAsync(Token);
        AssertFrozen(true);

        await FinishCheckAsync(restarted);
        AssertFrozen(false);
    }

    [Fact]
    public async Task Nothing_is_touched_before_the_setup_is_confirmed()
    {
        _store.Settings = CreateSettings() with { IsConfirmed = false };
        var engine = CreateEngine();
        await engine.StartAsync(Token);
        await FinishCheckAsync(engine);

        AssertFrozen(false);
        Assert.Null(_firewall.Policy);
        Assert.Equal(0, _network.ServiceRequests);
        Assert.Equal(FakeNetwork.AllowedAddress, engine.GetStatus().V4Address);

        await engine.UpdateSettingsAsync(CreateSettings(), Token);
        AssertFrozen(true);
    }

    [Fact]
    public async Task Sleep_freezes_until_a_check_after_waking()
    {
        var engine = await StartSafeAsync();
        await engine.SuspendAsync(Token);
        AssertFrozen(true);

        await engine.ResumeAsync(Token);
        AssertFrozen(true);

        await FinishCheckAsync(engine);
        AssertFrozen(false);
    }

    [Fact]
    public async Task Cancelled_sleep_is_noticed()
    {
        var engine = await StartSafeAsync();
        await engine.SuspendAsync(Token);

        _time.Advance(TimeSpan.FromMinutes(2));
        await engine.StepAsync(Token);
        await FinishCheckAsync(engine);

        AssertFrozen(false);
    }

    [Fact]
    public async Task Removing_a_program_releases_it()
    {
        _network.Address = null;
        var engine = CreateEngine();
        await engine.StartAsync(Token);

        await engine.UpdateSettingsAsync(CreateSettings() with { CustomPrograms = [] }, Token);

        AssertFrozen(false);
    }

    private static ZaslonSettings CreateSettings() => new()
    {
        IsConfirmed = true,
        CustomPrograms = [new ProtectedProgram("app", "App", [new ProcessMatcher(MatchKind.ExecutableName, "app")])],
        AllowedAddresses = [FakeNetwork.AllowedAddress],
    };

    private ProtectionEngine CreateEngine()
    {
        var firewall = new FirewallSynchronizer(_firewall, _firewall, _network, _time);
        var guard = new ProgramGuard(_processes, new ProcessFreezer(_suspender, _freezeJournal), firewall);
        var checks = new CheckScheduler(new NetworkChecker(_network, _network), _time);
        return new ProtectionEngine(guard, firewall, checks, _network, _store, _store, _store, _journal, _time);
    }

    private async Task<ProtectionEngine> StartSafeAsync()
    {
        var engine = CreateEngine();
        await engine.StartAsync(Token);
        await FinishCheckAsync(engine);
        AssertFrozen(false);
        return engine;
    }

    private async Task StartDueCheckAsync(ProtectionEngine engine, int seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        await engine.StepAsync(Token);
    }

    private static async Task FinishCheckAsync(ProtectionEngine engine)
    {
        await engine.RunningCheck!;
        await engine.StepAsync(Token);
    }

    private void AssertFrozen(bool expected)
    {
        Assert.Equal(expected, _processes.IsFrozen(_app));
        Assert.Equal(expected, _processes.IsFrozen(_child));
        Assert.False(_processes.IsFrozen(_other));
    }
}
