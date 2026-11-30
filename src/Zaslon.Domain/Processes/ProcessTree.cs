namespace Zaslon.Domain.Processes;

/// <summary>Parent-child relations of a process snapshot.</summary>
public sealed class ProcessTree
{
    private readonly IReadOnlyCollection<ProcessInfo> _processes;
    private readonly ILookup<int, ProcessInfo> _childrenByParentPid;

    public ProcessTree(IReadOnlyCollection<ProcessInfo> processes)
    {
        _processes = processes;
        _childrenByParentPid = processes.ToLookup(process => process.ParentPid);
    }

    /// <summary>
    /// Returns roots and all their descendants, parents before children.
    /// An excluded process is skipped together with its descendants, unless they are roots themselves.
    /// </summary>
    public IReadOnlyList<ProcessInfo> CollectWithDescendants(
        Func<ProcessInfo, bool> isRoot,
        Func<ProcessInfo, bool> isExcluded)
    {
        var collected = new List<ProcessInfo>();
        var seen = new HashSet<ProcessIdentity>();
        var queue = new Queue<ProcessInfo>(_processes.Where(isRoot));

        while (queue.TryDequeue(out var process))
        {
            if (isExcluded(process) || !seen.Add(process.Identity))
            {
                continue;
            }

            collected.Add(process);
            foreach (var child in ChildrenOf(process))
            {
                queue.Enqueue(child);
            }
        }

        return collected;
    }

    /// <summary>A "child" older than its parent belongs to an earlier process that had the same PID.</summary>
    private IEnumerable<ProcessInfo> ChildrenOf(ProcessInfo parent) =>
        _childrenByParentPid[parent.Pid]
            .Where(child => child.Pid != parent.Pid && child.Identity.StartedAt >= parent.Identity.StartedAt);
}
