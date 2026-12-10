using System.Text;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Processes;

/// <summary>Remembers path and command line of known processes. Not thread-safe.</summary>
public sealed class MacProcessCatalog : IProcessCatalog
{
    /// <summary>Processes may start between counting and listing them.</summary>
    private const int Reserve = 64;

    private Dictionary<ProcessIdentity, ProcessInfo> _known = [];

    public IReadOnlyList<ProcessInfo> List()
    {
        var processes = new List<ProcessInfo>();
        foreach (var pid in ListPids())
        {
            if (ProcessStatus.Read(pid) is { IsZombie: false } status)
            {
                processes.Add(IsComplete(status.Identity) ? _known[status.Identity] : Describe(status));
            }
        }

        _known = processes.ToDictionary(process => process.Identity);
        return processes;
    }

    private static unsafe int[] ListPids()
    {
        var capacity = LibSystem.ListAllPids(null, 0) + Reserve;
        var pids = new int[capacity];
        fixed (int* buffer = pids)
        {
            var count = LibSystem.ListAllPids(buffer, capacity * sizeof(int));
            return count > 0 ? pids[..Math.Min(count, capacity)] : [];
        }
    }

    /// <summary>A process caught while starting has no command line yet, so it is read again.</summary>
    private bool IsComplete(ProcessIdentity identity) =>
        _known.TryGetValue(identity, out var process) && process is { Path: not null, CommandLine: not null };

    private static ProcessInfo Describe(ProcessStatus status)
    {
        var path = ReadPath(status.Identity.Pid);
        var name = path is null ? status.ShortName : Path.GetFileName(path);
        return new ProcessInfo(status.Identity, status.ParentPid, name, path)
        {
            CommandLine = ProcessArguments.Read(status.Identity.Pid),
        };
    }

    private static unsafe string? ReadPath(int pid)
    {
        var buffer = stackalloc byte[LibSystem.MaxPathSize];
        var length = LibSystem.GetProcessPath(pid, buffer, LibSystem.MaxPathSize);
        return length > 0 ? Encoding.UTF8.GetString(buffer, length) : null;
    }
}
