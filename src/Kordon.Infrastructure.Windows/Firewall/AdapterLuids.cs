using System.Net.NetworkInformation;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Kordon.Infrastructure.Windows.Firewall;

internal static class AdapterLuids
{
    /// <summary>Returns LUIDs of those adapters that exist right now: a LUID of a removed adapter may be reused.</summary>
    public static IReadOnlyList<ulong> Resolve(IReadOnlyCollection<Guid> adapterIds) =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Select(adapter => Guid.TryParse(adapter.Id, out var id) ? id : Guid.Empty)
            .Where(adapterIds.Contains)
            .Select(GetLuid)
            .OfType<ulong>(),
    ];

    private static ulong? GetLuid(Guid adapterId) =>
        PInvoke.ConvertInterfaceGuidToLuid(adapterId, out var luid) == WIN32_ERROR.NO_ERROR ? luid.Value : null;
}
