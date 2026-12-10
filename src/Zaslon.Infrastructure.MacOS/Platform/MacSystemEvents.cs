using System.Net.NetworkInformation;
using Zaslon.Application.Abstractions;

namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>
/// There is no warning before sleep: programs stay as they are and are checked on waking.
/// Without a firewall there are no rules to update when a program is installed.
/// </summary>
internal sealed class MacSystemEvents : ISystemEvents, IDisposable
{
    private readonly WakeDetector _wake = new();

    public MacSystemEvents()
    {
        NetworkChange.NetworkAddressChanged += OnNetworkChanged;
        _wake.Resumed += OnResumed;
    }

    public event Action? NetworkChanged;

    public event Action? Suspending
    {
        add { }
        remove { }
    }

    public event Action? Resumed;

    public event Action? InstalledProgramsChanged
    {
        add { }
        remove { }
    }

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
        _wake.Dispose();
    }

    private void OnNetworkChanged(object? sender, EventArgs e) => NetworkChanged?.Invoke();

    private void OnResumed() => Resumed?.Invoke();
}
