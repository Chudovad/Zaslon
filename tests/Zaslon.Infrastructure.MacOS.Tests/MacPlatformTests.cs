using Zaslon.Infrastructure.MacOS.Network;
using Zaslon.Infrastructure.MacOS.Platform;

namespace Zaslon.Infrastructure.MacOS.Tests;

public sealed class MacPlatformTests
{
    [Fact]
    public void Boot_has_an_identifier()
    {
        MacOS.Require();

        Assert.False(string.IsNullOrWhiteSpace(new MacBootIdentity().GetBootId()));
    }

    [Fact]
    public void Network_is_described_the_same_way_twice()
    {
        MacOS.Require();
        var environment = new MacNetworkEnvironment(TimeProvider.System);

        Assert.Equal(environment.GetFingerprint(), environment.GetFingerprint());
        Assert.NotNull(environment.GetProxy());
        Assert.All(environment.GetAdapters(), adapter => Assert.Matches("^(service|if):.+", adapter.Id));
    }

    [Fact]
    public void Daemon_labels_differ_for_installed_and_debug_services()
    {
        Assert.Equal("io.github.chudovad.zaslon", LaunchdLabels.Daemon("Zaslon"));
        Assert.Equal("io.github.chudovad.zaslon.dev", LaunchdLabels.Daemon("Zaslon.Dev"));
    }
}
