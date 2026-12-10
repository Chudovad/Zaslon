using Zaslon.App.ViewModels;
using Zaslon.Contracts;
using Zaslon.Domain.Network;
using Zaslon.Domain.Settings;

namespace Zaslon.App.Tests;

public sealed class SetupViewModelTests
{
    private readonly FakeServiceClient _client = new();
    private readonly SetupViewModel _setup;

    public SetupViewModelTests()
    {
        _setup = new SetupViewModel(_client);
        _client.Receive(new ZaslonSettings());
        _client.Receive(new NetworkAdapter(Guid.NewGuid().ToString(), "Vpn", "Tunnel", IsUp: true, InstanceId: 1));
        _client.Receive(Statuses.NotConfigured with { V4Address = "203.0.113.7", V4Country = "DE" });
    }

    [Fact]
    public void Nothing_is_allowed_by_itself()
    {
        _setup.Executables.TryAdd("app.exe");

        Assert.False(_setup.IsV4Allowed || _setup.IsCountryAllowed);
        Assert.False(_setup.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void A_program_is_required()
    {
        _setup.IsV4Allowed = true;
        _setup.VpnExit.IsProxy = true;
        Assert.False(_setup.ConfirmCommand.CanExecute(null));

        _setup.Presets.Items[0].IsSelected = true;
        Assert.True(_setup.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void A_way_to_the_network_is_required()
    {
        _setup.IsV4Allowed = true;
        _setup.Executables.TryAdd("app.exe");
        Assert.False(_setup.ConfirmCommand.CanExecute(null));

        _setup.VpnExit.Adapters.Items[0].IsSelected = true;
        Assert.True(_setup.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void Changed_address_must_be_confirmed_again()
    {
        _setup.IsV4Allowed = true;
        _setup.IsCountryAllowed = true;
        _client.Receive(Statuses.NotConfigured with { V4Address = "198.51.100.1", V4Country = "DE" });

        Assert.False(_setup.IsV4Allowed);
        Assert.True(_setup.IsCountryAllowed);
    }

    [Fact]
    public async Task Confirmation_saves_what_was_chosen()
    {
        _setup.IsV4Allowed = true;
        _setup.VpnExit.Adapters.Items[0].IsSelected = true;
        _setup.Executables.TryAdd("app.exe");
        await _setup.ConfirmCommand.ExecuteAsync(null);

        var settings = Assert.IsType<SaveSettingsMessage>(Assert.Single(_client.Sent)).Settings;
        Assert.True(settings.IsConfirmed);
        Assert.Equal(["203.0.113.7"], settings.AllowedAddresses);
        Assert.Empty(settings.AllowedCountries);
        Assert.Equal("Vpn", Assert.Single(settings.Adapters).Name);
        Assert.Equal("app", Assert.Single(settings.CustomPrograms).Name);
    }
}
