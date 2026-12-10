using Zaslon.Domain.Processes;

namespace Zaslon.Domain.Programs;

/// <summary>Processes that are never frozen, whatever the rules say.</summary>
public sealed class FreezeExemptions
{
    private const int LastSystemPid = 4;

    private static readonly string[] OwnNames = ["Zaslon.Service", "Zaslon.App"];

    private static readonly string[] WindowsSystemNames =
    [
        "audiodg", "consent", "csrss", "ctfmon", "dllhost", "dwm", "explorer", "fontdrvhost", "LogonUI", "lsaiso",
        "lsass", "MsMpEng", "Registry", "RuntimeBroker", "SearchHost", "services", "ShellExperienceHost", "sihost",
        "smss", "spoolsv", "StartMenuExperienceHost", "svchost", "System", "taskhostw", "Taskmgr",
        "TextInputHost", "userinit", "WerFault", "wininit", "winlogon", "WmiPrvSE",
    ];

    /// <summary>None of these names occurs on Windows, so both lists apply everywhere.</summary>
    private static readonly string[] MacSystemNames =
    [
        "cfprefsd", "configd", "ControlCenter", "coreaudiod", "distnoted", "Dock", "Finder", "kernel_task",
        "launchd", "loginwindow", "logd", "mDNSResponder", "notifyd", "opendirectoryd", "powerd", "securityd",
        "sshd", "syspolicyd", "SystemUIServer", "UserEventAgent", "WindowServer",
    ];

    /// <summary>The Cowork service runs a virtual machine that may hang when its host is frozen.</summary>
    private static readonly HashSet<string> FilteredOnly = new(StringComparer.OrdinalIgnoreCase) { "cowork-svc" };

    private readonly HashSet<string> _untouchable;

    public FreezeExemptions(IEnumerable<string> userNames)
    {
        IEnumerable<string> names = [.. OwnNames, .. WindowsSystemNames, .. MacSystemNames, .. userNames];
        _untouchable = names.Select(ExecutableName.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool Contains(ProcessInfo process) =>
        process.Pid <= LastSystemPid
        || IsUntouchable(process.Name)
        || FilteredOnly.Contains(ExecutableName.Normalize(process.Name));

    /// <summary>Neither frozen nor restricted by the firewall.</summary>
    public bool IsUntouchable(string executableName) => _untouchable.Contains(ExecutableName.Normalize(executableName));
}
