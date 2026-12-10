using System.Net;
using System.Net.NetworkInformation;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Network;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>Listing adapters asks configd, so the list is kept until the network changes or it gets old.</summary>
public sealed class MacNetworkEnvironment(TimeProvider timeProvider) : INetworkEnvironment
{
    private static readonly TimeSpan AdaptersLifetime = TimeSpan.FromSeconds(5);

    /// <summary>Tunnels of VPN clients; the number after the prefix changes on every connection.</summary>
    private static readonly string[] TunnelPrefixes = ["utun", "ipsec", "ppp"];

    private readonly Lock _lock = new();
    private IReadOnlyList<NetworkAdapter> _adapters = [];
    private DateTimeOffset _adaptersExpireAt;
    private string? _routes;

    public string GetFingerprint()
    {
        var routes = NetworkFingerprint.Read();
        lock (_lock)
        {
            if (routes != _routes)
            {
                _routes = routes;
                _adaptersExpireAt = DateTimeOffset.MinValue;
            }
        }

        return $"{routes}\n{GetProxy()}";
    }

    public SystemProxy GetProxy() => MacProxyReader.Read();

    public IReadOnlyList<NetworkAdapter> GetAdapters()
    {
        lock (_lock)
        {
            var now = timeProvider.GetUtcNow();
            if (now >= _adaptersExpireAt)
            {
                _adapters = ReadAdapters();
                _adaptersExpireAt = now + AdaptersLifetime;
            }

            return _adapters;
        }
    }

    private static NetworkAdapter[] ReadAdapters()
    {
        var interfaces = NetworkInterface.GetAllNetworkInterfaces();
        var services = NetworkServices.Read();
        var internet = InternetRoute.FindSourceAddresses()
            .Select(source => InternetRoute.FindInterface(interfaces, source)?.Name)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        return
        [
            .. interfaces.Where(adapter => IsConnection(adapter, services))
                .Select(adapter => Describe(adapter, services.GetValueOrDefault(adapter.Name), internet.Contains(adapter.Name))),
        ];
    }

    /// <summary>
    /// The system keeps many interfaces of its own (awdl, llw, utun of iCloud) with link-local addresses only.
    /// An interface is shown if a network service uses it or it has an address that reaches beyond the link.
    /// </summary>
    private static bool IsConnection(NetworkInterface adapter, IReadOnlyDictionary<string, NetworkService> services) =>
        adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback
        && (services.ContainsKey(adapter.Name)
            || adapter.GetIPProperties().UnicastAddresses.Any(unicast => IsRoutable(unicast.Address)));

    private static bool IsRoutable(IPAddress address) =>
        !address.IsIPv6LinkLocal && !IPAddress.IsLoopback(address)
        && !(address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && address.GetAddressBytes() is [169, 254, ..]);

    /// <summary>
    /// The interface index changes when a VPN reconnects, which is what an instance is.
    /// A tunnel without a service gets a name without its number, so that the choice finds it after reconnecting.
    /// </summary>
    private static NetworkAdapter Describe(NetworkInterface adapter, NetworkService? service, bool leadsToInternet)
    {
        var tunnel = TunnelPrefixes.FirstOrDefault(prefix => adapter.Name.StartsWith(prefix, StringComparison.Ordinal));
        var (name, description) = (service, tunnel) switch
        {
            ({ Name: { } serviceName }, _) => (serviceName, adapter.Name),
            (null, not null) => ($"VPN ({tunnel})", tunnel),
            _ => (adapter.Name, adapter.Name),
        };
        return new NetworkAdapter(
            service is null ? $"if:{adapter.Name}" : $"service:{service.Id}",
            name,
            description,
            adapter.OperationalStatus == OperationalStatus.Up,
            LibSystem.GetInterfaceIndex(adapter.Name),
            leadsToInternet);
    }
}
