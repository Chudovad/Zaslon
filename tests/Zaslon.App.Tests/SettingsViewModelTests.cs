using Zaslon.App.ViewModels;
using Zaslon.Contracts;
using Zaslon.Domain.Network;
using Zaslon.Domain.Settings;

namespace Zaslon.App.Tests;

public sealed class SettingsViewModelTests
{
    private static readonly NetworkAdapter Vpn = new(Guid.NewGuid().ToString(), "Vpn", "Tunnel", IsUp: true, 1);
    private static readonly NetworkAdapter Ethernet = new(Guid.NewGuid().ToString(), "Ethernet", "Card", IsUp: true, 2);

    private readonly FakeServiceClient _client = new();
    private readonly SettingsViewModel _page;

    public SettingsViewModelTests()
    {
        _page = new SettingsViewModel(_client, autostart: null, ClaudeBackupTests.CreateViewModel());
        _client.Receive(new ZaslonSettings { Adapters = [new SelectedAdapter(Vpn.Id, Vpn.Name, Vpn.Description)] });
    }

    [Fact]
    public void Absent_adapter_stays_selected()
    {
        _client.Receive(Ethernet);

        Assert.Equal(Vpn.Id, Assert.Single(_page.VpnExit.Selected).Id);
        Assert.Equal(2, _page.VpnExit.Adapters.Items.Count);
        Assert.False(_page.IsDirty);
    }

    [Fact]
    public void Unsaved_choice_survives_a_new_adapter()
    {
        _client.Receive(Vpn);
        _page.VpnExit.Adapters.Items[0].IsSelected = false;
        _client.Receive(Vpn, Ethernet);

        Assert.Empty(_page.VpnExit.Selected);
        Assert.True(_page.IsDirty);
    }

    [Fact]
    public async Task Programs_are_not_cut_off_by_accident()
    {
        _client.Receive(Vpn);
        _page.VpnExit.Adapters.Items[0].IsSelected = false;
        await _page.SaveCommand.ExecuteAsync(null);
        Assert.Equal(VpnExitViewModel.MissingChoice, _page.Error);
        Assert.Empty(_client.Sent);

        _page.VpnExit.IsProxy = true;
        await _page.SaveCommand.ExecuteAsync(null);
        Assert.Empty(Assert.IsType<SaveSettingsMessage>(Assert.Single(_client.Sent)).Settings.Adapters);
    }

    [Fact]
    public void Adapter_that_leads_to_the_internet_is_first()
    {
        _client.Receive(Ethernet, Vpn with { LeadsToInternet = true });

        Assert.Equal("Vpn", _page.VpnExit.Adapters.Items[0].Title);
    }

    [Fact]
    public void Saved_settings_without_an_adapter_mean_a_proxy()
    {
        _client.Receive(new ZaslonSettings { IsConfirmed = true });

        Assert.True(_page.VpnExit.IsProxy);
        Assert.False(_page.IsDirty);
    }

    [Theory]
    [InlineData("http://plain.example\nhttps://a.example")]
    [InlineData("https://only-one.example")]
    public async Task Wrong_services_are_not_saved(string services)
    {
        _page.V4Services = services;
        await _page.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(_page.Error);
        Assert.Empty(_client.Sent);
    }

    [Fact]
    public async Task Cleared_interval_keeps_the_previous_one()
    {
        _page.SafeInterval = null;
        Assert.False(_page.IsDirty);

        _page.SafeInterval = 10;
        await _page.SaveCommand.ExecuteAsync(null);
        Assert.Single(_client.Sent);
    }
}
