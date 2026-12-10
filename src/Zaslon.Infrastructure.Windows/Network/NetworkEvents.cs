using System.ComponentModel;
using System.Net.NetworkInformation;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Networking.WinSock;
using Windows.Win32.NetworkManagement.IpHelper;

namespace Zaslon.Infrastructure.Windows.Network;

/// <summary>Tells that routes or addresses have changed.</summary>
internal sealed unsafe class NetworkEvents : IDisposable
{
    private readonly PIPFORWARD_CHANGE_CALLBACK _callback;
    private readonly HANDLE _registration;

    public NetworkEvents()
    {
        _callback = (_, _, _) => Changed?.Invoke();
        HANDLE registration;
        var result = PInvoke.NotifyRouteChange2(ADDRESS_FAMILY.AF_UNSPEC, _callback, null, false, &registration);
        if (result != WIN32_ERROR.NO_ERROR)
        {
            throw new Win32Exception((int)result);
        }

        _registration = registration;
        NetworkChange.NetworkAddressChanged += OnAddressChanged;
    }

    public event Action? Changed;

    public void Dispose()
    {
        NetworkChange.NetworkAddressChanged -= OnAddressChanged;
        PInvoke.CancelMibChangeNotify2(_registration);
        GC.KeepAlive(_callback);
    }

    private void OnAddressChanged(object? sender, EventArgs eventArgs) => Changed?.Invoke();
}
