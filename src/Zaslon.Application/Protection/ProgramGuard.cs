using System.Text.Json;
using Zaslon.Application.Abstractions;
using Zaslon.Application.Freezing;
using Zaslon.Domain.Processes;
using Zaslon.Domain.Programs;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Protection;

/// <summary>Applies the decision of the state machine to processes and the firewall. Not thread-safe.</summary>
public sealed class ProgramGuard(IProcessCatalog catalog, ProcessFreezer freezer, FirewallSynchronizer firewall)
{
    private const int MaximumFreezePasses = 5;

    private IReadOnlyList<ProtectedProgram> _programs = [];
    private string? _selectorKey;
    private ProtectedProcessSelector _selector = new([], new FreezeExemptions([]));

    public int FrozenCount => freezer.Frozen.Count;

    public IReadOnlyList<string> RunningPrograms { get; private set; } = [];

    /// <summary>The selector remembers orphaned descendants, so it is replaced only when its rules change.</summary>
    public void Configure(ZaslonSettings settings, IEnumerable<string> knownExecutables)
    {
        _programs = settings.GetPrograms();
        firewall.Configure(settings, knownExecutables);

        var key = JsonSerializer.Serialize(new { Programs = _programs, settings.NeverFreeze });
        if (key != _selectorKey)
        {
            _selector = new ProtectedProcessSelector(_programs, settings.GetExemptions());
            _selectorKey = key;
        }
    }

    /// <summary>Takes over processes frozen by a previous run, even those whose parents have exited.</summary>
    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        await freezer.RecoverAsync(cancellationToken);
        _selector.Remember(freezer.Frozen);
    }

    public async Task EnforceAsync(bool mustFreeze, bool mustFilter, CancellationToken cancellationToken)
    {
        var selected = mustFreeze
            ? await FreezeAllAsync(cancellationToken)
            : await FreezeUnfilteredAsync(mustFilter, cancellationToken);

        UpdateFirewall(selected, mustFilter);
        RunningPrograms = GetRunningPrograms(selected);

        await freezer.ResumeExceptAsync(GetIdentitiesToHold(selected, mustFreeze, mustFilter), cancellationToken);
    }

    /// <summary>Repeats until no process is left that was started while its parent was being frozen.</summary>
    private async Task<IReadOnlyList<ProcessInfo>> FreezeAllAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ProcessInfo> selected = [];
        for (var pass = 0; pass < MaximumFreezePasses; pass++)
        {
            selected = _selector.Select(catalog.List());
            var frozen = await freezer.FreezeAsync(selected.Select(process => process.Identity), cancellationToken);
            if (frozen.Count == 0)
            {
                break;
            }
        }

        return selected;
    }

    /// <summary>Holds new executables until the firewall restricts them.</summary>
    private async Task<IReadOnlyList<ProcessInfo>> FreezeUnfilteredAsync(bool mustFilter, CancellationToken cancellationToken)
    {
        var selected = _selector.Select(catalog.List());
        if (mustFilter)
        {
            await freezer.FreezeAsync(GetUnfiltered(selected), cancellationToken);
        }

        return selected;
    }

    private void UpdateFirewall(IReadOnlyList<ProcessInfo> selected, bool mustFilter)
    {
        if (mustFilter)
        {
            firewall.Apply(selected.Select(process => process.Path).OfType<string>());
        }
        else
        {
            firewall.Remove();
        }
    }

    private HashSet<ProcessIdentity> GetIdentitiesToHold(
        IReadOnlyList<ProcessInfo> selected, bool mustFreeze, bool mustFilter) => (mustFreeze, mustFilter) switch
    {
        (true, _) => [.. selected.Select(process => process.Identity)],
        (false, true) => [.. GetUnfiltered(selected)],
        _ => [],
    };

    private IEnumerable<ProcessIdentity> GetUnfiltered(IReadOnlyList<ProcessInfo> selected) =>
        selected.Where(process => firewall.IsWaitingForFilter(process.Path)).Select(process => process.Identity);

    private string[] GetRunningPrograms(IReadOnlyList<ProcessInfo> selected) =>
        [.. _programs.Where(program => selected.Any(program.Matches)).Select(program => program.Name)];
}
