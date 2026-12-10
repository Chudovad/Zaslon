using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>
/// Asks the routing table which address and interface traffic to the internet would leave from:
/// connecting a UDP socket chooses a route but sends nothing.
/// </summary>
internal static class InternetRoute
{
    /// <summary>Any public addresses will do.</summary>
    private static readonly IPAddress[] PublicAddresses = [IPAddress.Parse("1.1.1.1"), IPAddress.Parse("2606:4700:4700::1111")];

    private const int Port = 53;

    public static IReadOnlyList<IPAddress> FindSourceAddresses() =>
        [.. PublicAddresses.Select(FindSource).OfType<IPAddress>()];

    public static NetworkInterface? FindInterface(IReadOnlyList<NetworkInterface> interfaces, IPAddress source) =>
        interfaces.FirstOrDefault(adapter =>
            adapter.GetIPProperties().UnicastAddresses.Any(unicast => unicast.Address.Equals(source)));

    private static IPAddress? FindSource(IPAddress destination)
    {
        try
        {
            using var socket = new Socket(destination.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect(destination, Port);
            return (socket.LocalEndPoint as IPEndPoint)?.Address;
        }
        catch (SocketException)
        {
            return null;
        }
    }
}
