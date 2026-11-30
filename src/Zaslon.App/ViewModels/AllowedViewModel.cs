using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zaslon.App.Services;
using Zaslon.App.Texts;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

internal sealed partial class AllowedViewModel : SettingsPageViewModel
{
    public AllowedViewModel(IServiceClient client) : base(client)
    {
        Addresses.Changed += OnEdited;
        Countries.Changed += OnEdited;
        client.StatusChanged += UpdateCurrent;
    }

    public TextListViewModel Addresses { get; } = TextLists.CreateAddresses();

    public TextListViewModel Countries { get; } = TextLists.CreateCountries();

    [ObservableProperty]
    public partial string? CurrentV4 { get; private set; }

    [ObservableProperty]
    public partial string? CurrentV6 { get; private set; }

    [ObservableProperty]
    public partial string? CurrentCountry { get; private set; }

    [ObservableProperty]
    public partial string? CurrentCountryName { get; private set; }

    protected override void Load(ZaslonSettings settings)
    {
        Addresses.Load(settings.AllowedAddresses);
        Countries.Load(settings.AllowedCountries);
    }

    protected override ZaslonSettings Apply(ZaslonSettings settings) => settings with
    {
        AllowedAddresses = Addresses.Values,
        AllowedCountries = Countries.Values,
    };

    private void UpdateCurrent()
    {
        CurrentV4 = Client.Status?.V4Address;
        CurrentV6 = Client.Status?.V6Address;
        CurrentCountry = Client.Status?.V4Country;
        CurrentCountryName = CurrentCountry is null ? null : CountryNames.Describe(CurrentCountry);
    }

    [RelayCommand]
    private void AddAddress(string address) => Addresses.TryAdd(address);

    [RelayCommand]
    private void AddCountry(string country) => Countries.TryAdd(country);
}
