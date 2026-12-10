using System.Net.NetworkInformation;
using Zaslon.Infrastructure.Windows.Network;

namespace Zaslon.Infrastructure.Windows.Firewall;

internal static class AdapterLuids
{
    /// <summary>Returns LUIDs of those adapters that exist right now: a LUID of a removed adapter may be reused.</summary>
    public static IReadOnlyList<ulong> Resolve(IReadOnlyCollection<string> adapterIds) =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Select(adapter => Guid.TryParse(adapter.Id, out var id) ? id : Guid.Empty)
            .Where(id => adapterIds.Any(selected => Guid.TryParse(selected, out var guid) && guid == id))
            .Select(AdapterLuid.Find)
            .OfType<ulong>(),
    ];
}
