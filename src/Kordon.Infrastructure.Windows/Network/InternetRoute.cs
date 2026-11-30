using System.Net;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.NetworkManagement.IpHelper;
using Windows.Win32.Networking.WinSock;

namespace Kordon.Infrastructure.Windows.Network;

/// <summary>Asks the routing table which adapter leads to the internet. Nothing is sent.</summary>
internal static unsafe class InternetRoute
{
    /// <summary>Any public address will do.</summary>
    private static readonly uint PublicAddress = BitConverter.ToUInt32(IPAddress.Parse("1.1.1.1").GetAddressBytes());

    public static ulong? FindAdapter()
    {
        var destination = new SOCKADDR_INET();
        destination.Ipv4.sin_family = ADDRESS_FAMILY.AF_INET;
        destination.Ipv4.sin_addr.S_un.S_addr = PublicAddress;

        MIB_IPFORWARD_ROW2 route;
        SOCKADDR_INET source;
        return PInvoke.GetBestRoute2(null, 0, null, &destination, 0, &route, &source) == WIN32_ERROR.NO_ERROR
            ? route.InterfaceLuid.Value
            : null;
    }
}
