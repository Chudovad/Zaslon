using Zaslon.Domain.Processes;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Processes;

/// <summary>What the kernel tells about a process without special rights.</summary>
internal readonly record struct ProcessStatus(ProcessIdentity Identity, int ParentPid, string ShortName, bool IsStopped, bool IsZombie)
{
    public static unsafe ProcessStatus? Read(int pid)
    {
        BsdInfo info;
        if (LibSystem.GetProcessInfo(pid, LibSystem.ProcessBsdInfo, 0, &info, sizeof(BsdInfo)) != sizeof(BsdInfo))
        {
            return null;
        }

        return new ProcessStatus(
            new ProcessIdentity(pid, info.StartedAt),
            (int)info.ParentPid,
            info.ShortName,
            info.Status == BsdInfo.StatusStopped,
            info.Status == BsdInfo.StatusZombie);
    }

    /// <summary>A zombie has exited already: only its parent has not collected it yet.</summary>
    public static ProcessStatus? ReadAlive(ProcessIdentity identity) =>
        Read(identity.Pid) is { IsZombie: false } status && status.Identity == identity ? status : null;
}
