using Zaslon.Application.Abstractions;
using Zaslon.Domain.Firewall;
using Zaslon.Domain.Network;
using Zaslon.Domain.Programs;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Protection;

/// <summary>Keeps firewall rules in line with settings, executables and adapters. Not thread-safe.</summary>
public sealed class FirewallSynchronizer(
    IFirewall firewall, IExecutableFinder finder, INetworkEnvironment environment, TimeProvider timeProvider)
{
    private static readonly TimeSpan FindInterval = TimeSpan.FromSeconds(30);

    private readonly HashSet<string> _executables = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _filtered = new(StringComparer.OrdinalIgnoreCase);
    private ZaslonSettings _settings = new();
    private IReadOnlyList<ProtectedProgram> _programs = [];
    private FreezeExemptions _exemptions = new([]);
    private string? _appliedKey;
    private DateTimeOffset _nextFindAt;

    /// <summary>Why the rules could not be applied, or null.</summary>
    public string? Error { get; private set; }

    public IReadOnlyCollection<string> Executables => _executables;

    public void Configure(ZaslonSettings settings, IEnumerable<string> knownExecutables)
    {
        _settings = settings;
        _programs = settings.GetPrograms();
        _exemptions = settings.GetExemptions();
        _executables.UnionWith(knownExecutables);
        _executables.RemoveWhere(path => !MustFilter(path));
        FindInstalled();
    }

    public void FindInstalled() => _nextFindAt = DateTimeOffset.MinValue;

    public bool IsWaitingForFilter(string? path) => path is not null && MustFilter(path) && !_filtered.Contains(path);

    /// <summary>Returns false when the rules could not be applied; the next call tries again.</summary>
    public bool Apply(IEnumerable<string> runningExecutables)
    {
        _executables.UnionWith(runningExecutables.Where(MustFilter));
        AddInstalledExecutables();
        _executables.RemoveWhere(path => !finder.Exists(path));

        var adapters = AdapterSelection.FindPresent(_settings.Adapters, environment.GetAdapters());
        var key = CreateKey(adapters);
        return key == _appliedKey || TryChange(key, () =>
        {
            firewall.Apply(new FirewallPolicy([.. _executables], [.. adapters.Select(adapter => adapter.Id)]));
            _filtered = new HashSet<string>(_executables, StringComparer.OrdinalIgnoreCase);
        });
    }

    public bool Remove() => _appliedKey == string.Empty || TryChange(string.Empty, () =>
    {
        firewall.RemoveAll();
        _filtered.Clear();
    });

    private bool MustFilter(string path) =>
        _programs.Any(program => program.MatchesExecutable(path)) && !_exemptions.IsUntouchable(Path.GetFileName(path));

    private void AddInstalledExecutables()
    {
        var now = timeProvider.GetUtcNow();
        if (now < _nextFindAt)
        {
            return;
        }

        _nextFindAt = now + FindInterval;
        _executables.UnionWith(finder.Find(_programs).Where(MustFilter));
    }

    private string CreateKey(IEnumerable<NetworkAdapter> adapters) => string.Join('|',
    [
        "rules",
        .. _executables.Order(StringComparer.OrdinalIgnoreCase),
        .. adapters.Select(adapter => $"{adapter.Id}:{adapter.InstanceId}").Order(),
    ]);

    private bool TryChange(string key, Action change)
    {
        try
        {
            change();
            (_appliedKey, Error) = (key, null);
            return true;
        }
        catch (Exception exception)
        {
            (_appliedKey, Error) = (null, exception.Message);
            return false;
        }
    }
}
