using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.Domain.Tests.Protection;

public sealed class ProtectionStateMachineTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly ProtectionStateMachine _machine = new(ProtectionMode.Active);

    [Fact]
    public void Holds_programs_frozen_until_the_first_check()
    {
        Assert.Equal(ProtectionState.Starting, _machine.State);
        Assert.True(_machine.MustFreeze);
    }

    [Fact]
    public void Safe_network_releases_programs()
    {
        Check(NetworkProblem.None);

        Assert.Equal(ProtectionState.Safe, _machine.State);
        Assert.False(_machine.MustFreeze);
        Assert.True(_machine.MustFilter);
    }

    [Fact]
    public void Problem_freezes_and_recovery_releases()
    {
        Check(NetworkProblem.None);
        Check(NetworkProblem.AddressNotAllowed);

        Assert.True(_machine.MustFreeze);
        Assert.Equal(NetworkProblem.AddressNotAllowed, _machine.Problem);

        Check(NetworkProblem.None);

        Assert.False(_machine.MustFreeze);
        Assert.Equal(NetworkProblem.None, _machine.Problem);
    }

    [Fact]
    public void Network_change_freezes_before_any_check()
    {
        Check(NetworkProblem.None);
        _machine.OnNetworkChanged();

        Assert.True(_machine.MustFreeze);
        Assert.Equal(FreezeReason.Checking, _machine.Reason);
    }

    [Fact]
    public void Check_started_before_a_network_change_is_ignored()
    {
        Check(NetworkProblem.None);
        var ticket = _machine.BeginCheck();
        _machine.OnNetworkChanged();

        Assert.False(_machine.CompleteCheck(ticket, NetworkProblem.None));
        Assert.True(_machine.MustFreeze);
    }

    [Fact]
    public void Check_started_with_old_settings_is_ignored()
    {
        var ticket = _machine.BeginCheck();
        _machine.OnSettingsChanged();

        Assert.False(_machine.CompleteCheck(ticket, NetworkProblem.None));
    }

    [Fact]
    public void Sleep_keeps_programs_frozen_until_a_check_after_waking()
    {
        Check(NetworkProblem.None);
        _machine.OnSuspending();

        Assert.Equal(FreezeReason.Sleeping, _machine.Reason);
        Assert.False(_machine.CompleteCheck(_machine.BeginCheck(), NetworkProblem.None));
        Assert.True(_machine.MustFreeze);

        _machine.OnResumed();
        Assert.True(_machine.MustFreeze);

        Check(NetworkProblem.None);
        Assert.False(_machine.MustFreeze);
    }

    [Fact]
    public void Pause_lifts_freezing_and_filters_and_ends_frozen()
    {
        _machine.Pause(Now.AddMinutes(15));
        Assert.False(_machine.MustFreeze);
        Assert.False(_machine.MustFilter);

        _machine.Tick(Now.AddMinutes(15).AddTicks(-1));
        Assert.Equal(ProtectionMode.Paused, _machine.Mode);

        _machine.Tick(Now.AddMinutes(15));
        Assert.Equal(ProtectionMode.Active, _machine.Mode);
        Assert.Equal(ProtectionState.Starting, _machine.State);
        Assert.True(_machine.MustFreeze);
    }

    [Fact]
    public void Pause_until_restart_never_expires()
    {
        _machine.Pause(until: null);
        _machine.Tick(Now.AddYears(10));

        Assert.Equal(ProtectionMode.Paused, _machine.Mode);
    }

    [Fact]
    public void Check_begun_during_a_pause_does_not_release_after_it()
    {
        _machine.Pause(Now);
        var ticket = _machine.BeginCheck();
        _machine.Tick(Now);

        Assert.False(_machine.CompleteCheck(ticket, NetworkProblem.None));
        Assert.True(_machine.MustFreeze);
    }

    [Fact]
    public void Turned_off_protection_ignores_problems_until_activated()
    {
        _machine.TurnOff();
        Check(NetworkProblem.AddressNotAllowed);

        Assert.False(_machine.MustFreeze);
        Assert.False(_machine.MustFilter);

        _machine.Activate();
        Assert.True(_machine.MustFreeze);
    }

    [Theory]
    [InlineData(ProtectionMode.NotConfigured)]
    [InlineData(ProtectionMode.Off)]
    public void Inactive_protection_cannot_be_paused(ProtectionMode mode)
    {
        var machine = new ProtectionStateMachine(mode);
        machine.Pause(Now);

        Assert.Equal(mode, machine.Mode);
        Assert.False(machine.MustFreeze);
    }

    [Fact]
    public void Activating_twice_does_not_freeze_again()
    {
        Check(NetworkProblem.None);
        _machine.Activate();

        Assert.False(_machine.MustFreeze);
    }

    [Fact]
    public void Problems_are_checked_more_often()
    {
        Assert.Equal(TimeSpan.FromSeconds(2), _machine.GetCheckInterval(CheckIntervals.Default));
        Check(NetworkProblem.None);
        Assert.Equal(TimeSpan.FromSeconds(5), _machine.GetCheckInterval(CheckIntervals.Default));
    }

    private void Check(NetworkProblem problem) => Assert.True(_machine.CompleteCheck(_machine.BeginCheck(), problem));
}
