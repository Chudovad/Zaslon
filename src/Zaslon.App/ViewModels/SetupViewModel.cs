using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zaslon.App.Services;
using Zaslon.App.Texts;
using Zaslon.Contracts;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

/// <summary>The first run: the user confirms the address of the VPN and chooses its adapter and programs.</summary>
internal sealed partial class SetupViewModel : ObservableObject
{
    private readonly IServiceClient _client;

    public SetupViewModel(IServiceClient client)
    {
        _client = client;
        Presets.Load(PresetOptions.Create([]));
        Presets.Changed += OnChoiceChanged;
        Executables.Changed += OnChoiceChanged;
        VpnExit.Changed += OnChoiceChanged;
        client.StatusChanged += UpdateAddresses;
        client.AdaptersChanged += ReloadAdapters;
        UpdateAddresses();
        ReloadAdapters();
    }

    public VpnExitViewModel VpnExit { get; } = new();

    public SelectionViewModel<string> Presets { get; } = new();

    public TextListViewModel Executables { get; } = TextLists.CreateExecutables();

    [ObservableProperty]
    public partial string? V4 { get; private set; }

    [ObservableProperty]
    public partial string? V6 { get; private set; }

    [ObservableProperty]
    public partial string? Country { get; private set; }

    [ObservableProperty]
    public partial string? CountryName { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial bool IsV4Allowed { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial bool IsV6Allowed { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial bool IsCountryAllowed { get; set; }

    [ObservableProperty]
    public partial string? Error { get; private set; }

    public bool IsAddressUnknown => V4 is null && V6 is null;

    private bool CanConfirm =>
        (IsV4Allowed || IsV6Allowed || IsCountryAllowed)
        && VpnExit.IsChosen
        && (Presets.Selected.Count > 0 || Executables.Values.Count > 0);

    /// <summary>A changed address must be confirmed again: it may already be the real one.</summary>
    private void UpdateAddresses()
    {
        var status = _client.Status;
        (V4, IsV4Allowed) = (status?.V4Address, IsV4Allowed && V4 == status?.V4Address);
        (V6, IsV6Allowed) = (status?.V6Address, IsV6Allowed && V6 == status?.V6Address);
        (Country, IsCountryAllowed) = (status?.V4Country, IsCountryAllowed && Country == status?.V4Country);
        CountryName = Country is null ? null : CountryNames.Describe(Country);
        OnPropertyChanged(nameof(IsAddressUnknown));
    }

    private void ReloadAdapters()
    {
        VpnExit.Load(_client.Adapters, VpnExit.Adapters.Selected);
        OnChoiceChanged();
    }

    private void OnChoiceChanged() => ConfirmCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private Task CheckAsync() => SendAsync(new CheckNowMessage());

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private Task ConfirmAsync() =>
        SendAsync(new SaveSettingsMessage(Apply(_client.Settings ?? new ZaslonSettings())));

    private ZaslonSettings Apply(ZaslonSettings settings) => settings with
    {
        IsConfirmed = true,
        AllowedAddresses = [.. GetAllowed(IsV4Allowed, V4), .. GetAllowed(IsV6Allowed, V6)],
        AllowedCountries = [.. GetAllowed(IsCountryAllowed, Country)],
        Adapters = VpnExit.Selected,
        EnabledPresets = Presets.Selected,
        CustomPrograms = [.. Executables.Values.Select(CustomProgram.FromExecutable)],
    };

    private static string[] GetAllowed(bool isAllowed, string? value) => isAllowed && value is not null ? [value] : [];

    private async Task SendAsync(ClientMessage message) => Error = await _client.SendAsync(message);
}
