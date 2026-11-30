using Zaslon.App.ViewModels;
using Zaslon.Contracts;
using Zaslon.Domain.Settings;

namespace Zaslon.App.Tests;

public sealed class SettingsPageTests
{
    private readonly FakeServiceClient _client = new();
    private readonly AllowedViewModel _page;

    public SettingsPageTests()
    {
        _page = new AllowedViewModel(_client);
        _client.Receive(new ZaslonSettings { AllowedAddresses = ["203.0.113.7"], AllowedCountries = ["DE"] });
    }

    private ZaslonSettings Saved => Assert.IsType<SaveSettingsMessage>(Assert.Single(_client.Sent)).Settings;

    [Fact]
    public void Loaded_page_is_clean()
    {
        Assert.False(_page.IsDirty);
        Assert.Equal(["203.0.113.7"], _page.Addresses.Values);
    }

    [Fact]
    public void Undone_edit_leaves_the_page_clean()
    {
        _page.Countries.TryAdd("nl");
        Assert.True(_page.IsDirty);

        _page.Countries.RemoveCommand.Execute(_page.Countries.Items[^1]);
        Assert.False(_page.IsDirty);
    }

    [Fact]
    public async Task Saving_sends_only_own_fields()
    {
        _page.Addresses.TryAdd("198.51.100.9/24");
        _client.Receive(_client.Settings! with { SafeIntervalSeconds = 9 });
        await _page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["203.0.113.7", "198.51.100.0/24"], Saved.AllowedAddresses);
        Assert.Equal(9, Saved.SafeIntervalSeconds);
        Assert.False(_page.IsDirty);
    }

    [Fact]
    public async Task Failed_saving_keeps_the_edit()
    {
        _client.Error = "нет связи";
        _page.Countries.TryAdd("NL");
        await _page.SaveCommand.ExecuteAsync(null);

        Assert.True(_page.IsDirty);
        Assert.Equal("нет связи", _page.Error);
    }

    [Fact]
    public void Edit_survives_settings_from_the_service()
    {
        _page.Countries.TryAdd("NL");
        _client.Receive(_client.Settings! with { IsConfirmed = true });

        Assert.Equal(["DE", "NL"], _page.Countries.Values);
    }

    [Fact]
    public void Wrong_text_is_not_added()
    {
        _page.Addresses.NewText = "не адрес";
        _page.Addresses.AddCommand.Execute(null);

        Assert.NotNull(_page.Addresses.Error);
        Assert.Single(_page.Addresses.Items);
    }
}
