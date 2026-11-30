using CommunityToolkit.Mvvm.ComponentModel;
using Kordon.Domain.Network;
using Kordon.Domain.Settings;

namespace Kordon.App.ViewModels;

/// <summary>
/// How programs reach the VPN: through its adapter or through a system proxy.
/// The proxy has to be chosen on purpose, because without it programs would be cut off from the network.
/// </summary>
internal sealed partial class VpnExitViewModel : ObservableObject
{
    public const string MissingChoice = "Отметьте адаптер VPN или выберите системный прокси";

    public VpnExitViewModel() => Adapters.Changed += () => Changed?.Invoke();

    public event Action? Changed;

    public SelectionViewModel<SelectedAdapter> Adapters { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAdapter))]
    public partial bool IsProxy { get; set; }

    public bool IsAdapter
    {
        get => !IsProxy;
        set => IsProxy = !value;
    }

    public bool IsChosen => IsProxy || Adapters.Selected.Count > 0;

    /// <summary>Empty for the system proxy.</summary>
    public IReadOnlyList<SelectedAdapter> Selected => IsProxy ? [] : Adapters.Selected;

    public void Load(IReadOnlyList<NetworkAdapter> present, IReadOnlyList<SelectedAdapter> selected) =>
        Adapters.Load(AdapterOptions.Create(present, selected));

    partial void OnIsProxyChanged(bool value) => Changed?.Invoke();
}
