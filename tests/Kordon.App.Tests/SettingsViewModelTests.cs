using Kordon.App.ViewModels;
using Kordon.Domain.Network;
using Kordon.Domain.Settings;

namespace Kordon.App.Tests;

public sealed class SettingsViewModelTests
{
    private static readonly NetworkAdapter Vpn = new(Guid.NewGuid(), "Vpn", "Tunnel", IsUp: true, 1);
    private static readonly NetworkAdapter Ethernet = new(Guid.NewGuid(), "Ethernet", "Card", IsUp: true, 2);

    private readonly FakeServiceClient _client = new();
    private readonly SettingsViewModel _page;

    public SettingsViewModelTests()
    {
        _page = new SettingsViewModel(_client, autostart: null);
        _client.Receive(new KordonSettings { Adapters = [new SelectedAdapter(Vpn.Id, Vpn.Name, Vpn.Description)] });
    }

    [Fact]
    public void Absent_adapter_stays_selected()
    {
        _client.Receive(Ethernet);

        Assert.Equal(Vpn.Id, Assert.Single(_page.Adapters.Selected).Id);
        Assert.Equal(2, _page.Adapters.Items.Count);
        Assert.False(_page.IsDirty);
    }

    [Fact]
    public void Unsaved_choice_survives_a_new_adapter()
    {
        _client.Receive(Vpn);
        _page.Adapters.Items[0].IsSelected = false;
        _client.Receive(Vpn, Ethernet);

        Assert.Empty(_page.Adapters.Selected);
        Assert.True(_page.IsDirty);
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
