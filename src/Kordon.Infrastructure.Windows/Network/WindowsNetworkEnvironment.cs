using System.Net.NetworkInformation;
using Kordon.Application.Abstractions;
using Kordon.Domain.Network;
using Kordon.Infrastructure.Windows.Platform;

namespace Kordon.Infrastructure.Windows.Network;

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

    private static NetworkAdapter[] ReadAdapters() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(Describe)
            .OfType<NetworkAdapter>(),
    ];

    private static NetworkAdapter? Describe(NetworkInterface adapter) =>
        Guid.TryParse(adapter.Id, out var id) && AdapterLuid.Find(id) is { } luid
            ? new NetworkAdapter(id, adapter.Name, adapter.Description, adapter.OperationalStatus == OperationalStatus.Up, luid)
            : null;
}
