using System.Net;

namespace Zaslon.Domain.Firewall;

/// <summary>Destinations that never leave the local network.</summary>
public static class LocalNetworks
{
    public static IReadOnlyList<IPNetwork> V4 { get; } = Parse(
        "10.0.0.0/8",
        "172.16.0.0/12",
        "192.168.0.0/16",
        "169.254.0.0/16",
        "224.0.0.0/4",
        "255.255.255.255/32");

    public static IReadOnlyList<IPNetwork> V6 { get; } = Parse("fc00::/7", "fe80::/10", "ff00::/8");

    private static IPNetwork[] Parse(params string[] networks) =>
        [.. networks.Select(network => IPNetwork.Parse(network))];
}
