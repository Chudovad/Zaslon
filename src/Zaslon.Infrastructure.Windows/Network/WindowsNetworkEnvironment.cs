using System.Net.NetworkInformation;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Network;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Infrastructure.Windows.Network;

/// <summary>Listing adapters is slow, so the list is kept until routes change or it gets old.</summary>
public sealed class WindowsNetworkEnvironment(ProtectedUser user, TimeProvider timeProvider) : INetworkEnvironment
{
    private static readonly TimeSpan AdaptersLifetime = TimeSpan.FromSeconds(5);

    private readonly UserProxyReader _proxyReader = new(user);
    private readonly Lock _lock = new();
    private IReadOnlyList<NetworkAdapter> _adapters = [];
    private DateTimeOffset _adaptersExpireAt;
    private string? _routes;

    public string GetFingerprint()
    {
        var routes = RouteFingerprint.Read();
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

    public SystemProxy GetProxy() => _proxyReader.Read();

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
        var internetAdapter = InternetRoute.FindAdapter();
        return
        [
            .. NetworkInterface.GetAllNetworkInterfaces()
                .Where(IsConnection)
                .Select(adapter => Describe(adapter, internetAdapter))
                .OfType<NetworkAdapter>(),
        ];
    }

    /// <summary>Filter modules and virtual switches are listed as adapters too, but carry no IP traffic.</summary>
    private static bool IsConnection(NetworkInterface adapter) =>
        adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback
        && (adapter.Supports(NetworkInterfaceComponent.IPv4) || adapter.Supports(NetworkInterfaceComponent.IPv6));

    private static NetworkAdapter? Describe(NetworkInterface adapter, ulong? internetAdapter) =>
        Guid.TryParse(adapter.Id, out var id) && AdapterLuid.Find(id) is { } luid
            ? new NetworkAdapter(
                id.ToString(),
                adapter.Name,
                adapter.Description,
                adapter.OperationalStatus == OperationalStatus.Up,
                luid,
                LeadsToInternet: luid == internetAdapter)
            : null;
}
