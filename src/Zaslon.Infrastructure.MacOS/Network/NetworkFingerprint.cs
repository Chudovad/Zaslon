using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>
/// Describes the way to the internet: source addresses, their interfaces, own IPv4 addresses and gateways.
/// Interfaces of virtual machines and containers do not lead outside, so they come and go unnoticed.
/// IPv6 addresses are left out: macOS replaces its temporary addresses on its own, and the network stays the same.
/// </summary>
internal static class NetworkFingerprint
{
    public static string Read()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces();
        var lines = InternetRoute.FindSourceAddresses().Select(source => Describe(interfaces, source));
        return string.Join('\n', lines);
    }

    private static string Describe(IReadOnlyList<NetworkInterface> interfaces, IPAddress source)
    {
        var family = source.AddressFamily == AddressFamily.InterNetwork ? source.ToString() : "IPv6";
        if (InternetRoute.FindInterface(interfaces, source) is not { } adapter)
        {
            return family;
        }

        var properties = adapter.GetIPProperties();
        var addresses = properties.UnicastAddresses.Select(unicast => unicast.Address)
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork)
            .Concat(properties.GatewayAddresses.Select(gateway => gateway.Address))
            .Where(address => !address.IsIPv6LinkLocal)
            .Select(address => address.ToString())
            .Distinct()
            .Order(StringComparer.Ordinal);
        return $"{family} {adapter.Name} {string.Join(' ', addresses)}";
    }
}
