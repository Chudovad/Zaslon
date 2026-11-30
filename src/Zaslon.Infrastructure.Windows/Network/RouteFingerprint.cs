using System.ComponentModel;
using System.Net;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Networking.WinSock;
using Windows.Win32.NetworkManagement.IpHelper;

namespace Zaslon.Infrastructure.Windows.Network;

/// <summary>
/// Describes the routes that lead outside. Adapters of virtual machines and containers have none,
/// so they come and go unnoticed whatever their names are.
/// </summary>
internal static unsafe class RouteFingerprint
{
    private const int V4Bits = 32;
    private const int V6Bits = 128;

    private static readonly IPNetwork[] InternalNetworks =
    [
        .. new[]
        {
            "0.0.0.0/32", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12",
            "192.168.0.0/16", "224.0.0.0/4", "255.255.255.255/32", "::1/128", "fc00::/7", "fe80::/10", "ff00::/8",
        }.Select(network => IPNetwork.Parse(network)),
    ];

    public static string Read()
    {
        MIB_IPFORWARD_TABLE2* table;
        var result = PInvoke.GetIpForwardTable2(ADDRESS_FAMILY.AF_UNSPEC, &table);
        if (result != WIN32_ERROR.NO_ERROR)
        {
            throw new Win32Exception((int)result);
        }

        try
        {
            return Describe([.. ReadRoutes(table)]);
        }
        finally
        {
            PInvoke.FreeMibTable(table);
        }
    }

    /// <summary>Own addresses of adapters that lead outside are included: a new one means a new network.</summary>
    private static string Describe(Route[] routes)
    {
        var outside = routes.Where(LeadsOutside).ToList();
        var adapters = outside.Select(route => route.Adapter).ToHashSet();
        var addresses = routes.Where(route => IsOwnV4Address(route) && adapters.Contains(route.Adapter));
        return string.Join('\n', outside.Concat(addresses).Select(route => route.ToString()).Order(StringComparer.Ordinal));
    }

    private static bool LeadsOutside(Route route) =>
        (route.HasGateway || !IsHost(route)) && !InternalNetworks.Any(network => Covers(network, route));

    private static bool IsOwnV4Address(Route route) =>
        !route.HasGateway && route.PrefixLength == V4Bits && !InternalNetworks[^1].Contains(route.Destination)
        && route.Destination.GetAddressBytes().Length * 8 == V4Bits && !route.Destination.Equals(IPAddress.Broadcast);

    private static bool IsHost(Route route) =>
        route.PrefixLength == (route.Destination.GetAddressBytes().Length * 8 == V4Bits ? V4Bits : V6Bits);

    private static bool Covers(IPNetwork network, Route route) =>
        network.PrefixLength <= route.PrefixLength && network.Contains(route.Destination);

    private static List<Route> ReadRoutes(MIB_IPFORWARD_TABLE2* table)
    {
        var rows = table->Table.AsSpan((int)table->NumEntries);
        var routes = new List<Route>(rows.Length);
        foreach (ref readonly var row in rows)
        {
            var nextHop = ToAddress(row.NextHop);
            routes.Add(new Route(
                row.InterfaceLuid.Value,
                ToAddress(row.DestinationPrefix.Prefix),
                row.DestinationPrefix.PrefixLength,
                nextHop,
                row.Metric));
        }

        return routes;
    }

    private static IPAddress ToAddress(SOCKADDR_INET address)
    {
        const int v4Offset = 4;
        const int v6Offset = 8;
        var bytes = (byte*)&address;
        return address.si_family == ADDRESS_FAMILY.AF_INET
            ? new IPAddress(new ReadOnlySpan<byte>(bytes + v4Offset, V4Bits / 8))
            : new IPAddress(new ReadOnlySpan<byte>(bytes + v6Offset, V6Bits / 8));
    }

    private sealed record Route(ulong Adapter, IPAddress Destination, int PrefixLength, IPAddress NextHop, uint Metric)
    {
        public bool HasGateway { get; } = !NextHop.Equals(IPAddress.Any) && !NextHop.Equals(IPAddress.IPv6Any);
    }
}
