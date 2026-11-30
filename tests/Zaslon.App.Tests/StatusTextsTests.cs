using Zaslon.App.Texts;
using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.App.Tests;

public sealed class StatusTextsTests
{
    [Fact]
    public void Colour_follows_the_state()
    {
        Assert.Equal(Indicator.Safe, StatusTexts.Summarize(Statuses.Safe).Indicator);
        Assert.Equal(Indicator.Frozen, StatusTexts.Summarize(Statuses.Checking).Indicator);
        Assert.Equal(Indicator.Frozen, StatusTexts.Summarize(Statuses.Frozen(NetworkProblem.Offline)).Indicator);
        Assert.Equal(Indicator.Attention, StatusTexts.Summarize(Statuses.Paused).Indicator);
        Assert.Equal(Indicator.Attention, StatusTexts.Summarize(Statuses.NotConfigured).Indicator);
        Assert.Equal(Indicator.Attention, StatusTexts.Summarize(null).Indicator);
    }

    [Fact]
    public void Green_is_not_shown_without_firewall_rules() =>
        Assert.Equal(Indicator.Attention, StatusTexts.Summarize(Statuses.Safe with { FirewallError = "сбой" }).Indicator);

    [Fact]
    public void Starting_is_not_safe() =>
        Assert.Equal(Indicator.Attention, StatusTexts.Summarize(Statuses.Safe with { State = ProtectionState.Starting }).Indicator);
}
