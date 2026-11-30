using Kordon.Domain.Processes;

namespace Kordon.Domain.Programs;

/// <summary>Processes that are never frozen, whatever the rules say.</summary>
public sealed class FreezeExemptions
{
    private const int LastSystemPid = 4;

    private static readonly string[] OwnNames = ["Kordon.Service", "Kordon.App"];

    private static readonly string[] SystemNames =
    [
        "audiodg", "consent", "csrss", "ctfmon", "dllhost", "dwm", "explorer", "fontdrvhost", "LogonUI", "lsaiso",
        "lsass", "MsMpEng", "Registry", "RuntimeBroker", "SearchHost", "services", "ShellExperienceHost", "sihost",
        "smss", "spoolsv", "StartMenuExperienceHost", "svchost", "System", "taskhostw", "Taskmgr",
        "TextInputHost", "userinit", "WerFault", "wininit", "winlogon", "WmiPrvSE",
    ];

    /// <summary>The Cowork service runs a virtual machine that may hang when its host is frozen.</summary>
    private static readonly HashSet<string> FilteredOnly = new(StringComparer.OrdinalIgnoreCase) { "cowork-svc" };

    private readonly HashSet<string> _untouchable;

    public FreezeExemptions(IEnumerable<string> userNames)
    {
        IEnumerable<string> names = [.. OwnNames, .. SystemNames, .. userNames];
        _untouchable = names.Select(ExecutableName.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool Contains(ProcessInfo process) =>
        process.Pid <= LastSystemPid
        || IsUntouchable(process.Name)
        || FilteredOnly.Contains(ExecutableName.Normalize(process.Name));

    /// <summary>Neither frozen nor restricted by the firewall.</summary>
    public bool IsUntouchable(string executableName) => _untouchable.Contains(ExecutableName.Normalize(executableName));
}
