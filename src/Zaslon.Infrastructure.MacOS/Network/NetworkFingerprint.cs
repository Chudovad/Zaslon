using System.Net;
using System.Net.NetworkInformation;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>
/// Describes the way to the internet: source addresses, their interfaces, addresses and gateways.
/// Interfaces of virtual machines and containers do not lead outside, so they come and go unnoticed.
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
        if (InternetRoute.FindInterface(interfaces, source) is not { } adapter)
        {
            return source.ToString();
        }

        var properties = adapter.GetIPProperties();
        var addresses = properties.UnicastAddresses.Select(unicast => unicast.Address)
            .Concat(properties.GatewayAddresses.Select(gateway => gateway.Address))
            .Where(address => !address.IsIPv6LinkLocal)
            .Select(address => address.ToString())
            .Order(StringComparer.Ordinal);
        return $"{source} {adapter.Name} {string.Join(' ', addresses)}";
    }
}
