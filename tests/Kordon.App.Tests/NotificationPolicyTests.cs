using Kordon.App.Notifications;
using Kordon.Domain.Network;

namespace Kordon.App.Tests;

public sealed class NotificationPolicyTests
{
    private static readonly DateTimeOffset Now = TimeProvider.System.GetUtcNow();

    private readonly NotificationPolicy _policy = new(TimeProvider.System);

    [Fact]
    public void Normal_start_and_short_recheck_are_silent()
    {
        Assert.Null(_policy.Update(null));
        Assert.Null(_policy.Update(Statuses.Safe));
        Assert.Null(_policy.Update(Statuses.Checking));
        Assert.Null(_policy.Update(Statuses.Safe));
    }

    [Fact]
    public void Problem_is_announced_once_and_its_end_too()
    {
        _policy.Update(Statuses.Safe);

        Assert.Contains("адаптер", _policy.Update(Statuses.Frozen(NetworkProblem.AdapterMissing))!.Text);
        Assert.Null(_policy.Update(Statuses.Checking));
        Assert.Null(_policy.Update(Statuses.Frozen(NetworkProblem.AdapterMissing)));
        Assert.NotNull(_policy.Update(Statuses.Frozen(NetworkProblem.Offline)));
        Assert.Equal("Сеть снова разрешена", _policy.Update(Statuses.Safe)!.Title);
        Assert.Null(_policy.Update(Statuses.Safe));
    }

    [Fact]
    public void Lost_service_is_announced_once()
    {
        _policy.Update(Statuses.Safe);

        Assert.Equal("Служба не отвечает", _policy.Update(null)!.Title);
        Assert.Null(_policy.Update(null));
        Assert.Null(_policy.Update(Statuses.Safe));
    }

    [Fact]
    public void Firewall_error_is_announced_once()
    {
        _policy.Update(Statuses.Safe);
        var failed = Statuses.Safe with { FirewallError = "сбой" };

        Assert.Equal("сбой", _policy.Update(failed)!.Text);
        Assert.Null(_policy.Update(failed));
    }

    [Fact]
    public void Only_a_pause_that_ended_by_itself_is_announced()
    {
        _policy.Update(Statuses.Paused with { PausedUntil = Now.AddHours(1) });
        Assert.Null(_policy.Update(Statuses.Checking));

        _policy.Update(Statuses.Paused with { PausedUntil = Now.AddSeconds(-1) });
        Assert.Equal("Пауза закончилась", _policy.Update(Statuses.Checking)!.Title);
    }
}
