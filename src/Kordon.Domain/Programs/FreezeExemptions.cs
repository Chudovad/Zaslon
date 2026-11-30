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
    private static readonly string[] VirtualMachineHosts = ["cowork-svc"];

    private readonly HashSet<string> _names;

    public FreezeExemptions(IEnumerable<string> userNames)
    {
        IEnumerable<string> names = [.. OwnNames, .. SystemNames, .. VirtualMachineHosts, .. userNames];
        _names = names.Select(ExecutableName.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool Contains(ProcessInfo process) =>
        process.Pid <= LastSystemPid || _names.Contains(ExecutableName.Normalize(process.Name));
}
