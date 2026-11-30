using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kordon.App.Services;
using Kordon.App.Texts;
using Kordon.Domain.Settings;

namespace Kordon.App.ViewModels;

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

    protected override void Load(KordonSettings settings)
    {
        Addresses.Load(settings.AllowedAddresses);
        Countries.Load(settings.AllowedCountries);
    }

    protected override KordonSettings Apply(KordonSettings settings) => settings with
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
