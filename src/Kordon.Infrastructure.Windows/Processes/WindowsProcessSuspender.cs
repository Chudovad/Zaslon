using System.ComponentModel;
using System.Diagnostics;
using Kordon.Application.Abstractions;
using Kordon.Domain.Processes;
using Kordon.Infrastructure.Windows.Native;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.System.Threading;

namespace Kordon.Infrastructure.Windows.Processes;

public sealed class WindowsProcessSuspender : IProcessSuspender
{
    public ProcessRunState GetState(ProcessIdentity identity)
    {
        using var handle = ProcessHandles.OpenVerified(identity);
        if (handle is null || ProcessHandles.HasExited(handle))
        {
            return ProcessRunState.Gone;
        }

        return IsSuspended(identity.Pid) ? ProcessRunState.Suspended : ProcessRunState.Running;
    }

    public bool TrySuspend(ProcessIdentity identity) => Call(identity, NtDll.NtSuspendProcess);

    public bool TryResume(ProcessIdentity identity) => Call(identity, NtDll.NtResumeProcess);

    private static bool Call(ProcessIdentity identity, Func<SafeFileHandle, int> ntFunction)
    {
        using var handle = ProcessHandles.OpenVerified(identity, PROCESS_ACCESS_RIGHTS.PROCESS_SUSPEND_RESUME);
        return handle is not null && !ProcessHandles.HasExited(handle) && ntFunction(handle) >= 0;
    }

    /// <summary>
    /// The oldest thread decides: threads injected later may run in a frozen process,
    /// and an app may keep some of its own threads suspended.
    /// </summary>
    private static bool IsSuspended(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            var oldest = process.Threads.Cast<ProcessThread>().MinBy(thread => thread.StartTime);
            return oldest is not null && GetSuspendCount(oldest.Id) > 0;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private static uint GetSuspendCount(int threadId)
    {
        using var thread = PInvoke.OpenThread_SafeHandle(
            THREAD_ACCESS_RIGHTS.THREAD_QUERY_LIMITED_INFORMATION, false, (uint)threadId);
        if (thread.IsInvalid)
        {
            return 0;
        }

        var status = NtDll.NtQueryInformationThread(thread, NtDll.ThreadSuspendCount, out var count, sizeof(uint), out _);
        return status >= 0 ? count : 0;
    }
}
