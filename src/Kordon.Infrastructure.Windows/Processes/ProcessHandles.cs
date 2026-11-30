using Kordon.Domain.Processes;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.System.Threading;
using FILETIME = System.Runtime.InteropServices.ComTypes.FILETIME;

namespace Kordon.Infrastructure.Windows.Processes;

/// <summary>Opens processes and reads their start and exit time.</summary>
internal static class ProcessHandles
{
    private const PROCESS_ACCESS_RIGHTS QueryAccess = PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION;

    public static SafeFileHandle OpenForQuery(int pid) => Open(pid, QueryAccess);

    /// <summary>
    /// Opens a process only if the PID still belongs to it. An open handle keeps the PID from being reused,
    /// so the check stays valid while the handle is open.
    /// </summary>
    public static SafeFileHandle? OpenVerified(ProcessIdentity identity, PROCESS_ACCESS_RIGHTS access = default)
    {
        var handle = Open(identity.Pid, access | QueryAccess);
        if (!handle.IsInvalid && GetStartTime(handle) == identity.StartedAt)
        {
            return handle;
        }

        handle.Dispose();
        return null;
    }

    public static DateTimeOffset? GetStartTime(SafeFileHandle handle) =>
        PInvoke.GetProcessTimes(handle, out var created, out _, out _, out _) ? ToDateTimeOffset(created) : null;

    /// <summary>A handle held elsewhere keeps an exited process visible; its exit time gives it away.</summary>
    public static bool HasExited(SafeFileHandle handle) =>
        PInvoke.GetProcessTimes(handle, out _, out var exited, out _, out _)
        && (exited.dwHighDateTime | exited.dwLowDateTime) != 0;

    private static SafeFileHandle Open(int pid, PROCESS_ACCESS_RIGHTS access) =>
        PInvoke.OpenProcess_SafeHandle(access, false, (uint)pid);

    private static DateTimeOffset ToDateTimeOffset(FILETIME time) =>
        new(DateTime.FromFileTimeUtc(((long)time.dwHighDateTime << 32) | (uint)time.dwLowDateTime));
}
