using Zaslon.Domain.Processes;

namespace Zaslon.Domain.Programs;

/// <summary>
/// Finds the processes of protected programs with all their descendants. Remembers them,
/// so a descendant stays protected after its parent has exited. Not thread-safe.
/// </summary>
public sealed class ProtectedProcessSelector(IReadOnlyList<ProtectedProgram> programs, FreezeExemptions exemptions)
{
    private HashSet<ProcessIdentity> _known = [];

    public IReadOnlyList<ProcessInfo> Select(IReadOnlyCollection<ProcessInfo> processes)
    {
        var selected = new ProcessTree(processes).CollectWithDescendants(IsRoot, exemptions.Contains);
        _known = [.. selected.Select(process => process.Identity)];
        return selected;
    }

    /// <summary>Takes over processes selected before settings changed or the service restarted.</summary>
    public void Remember(IEnumerable<ProcessIdentity> processes) => _known.UnionWith(processes);

    private bool IsRoot(ProcessInfo process) =>
        _known.Contains(process.Identity) || programs.Any(program => program.Matches(process));
}
