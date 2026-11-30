using Windows.Win32;
using Windows.Win32.Foundation;

namespace Zaslon.Infrastructure.Windows.Network;

internal static class AdapterLuid
{
    public static ulong? Find(Guid adapterId) =>
        PInvoke.ConvertInterfaceGuidToLuid(adapterId, out var luid) == WIN32_ERROR.NO_ERROR ? luid.Value : null;
}
