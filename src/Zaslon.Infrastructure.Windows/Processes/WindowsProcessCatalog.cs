using System.Runtime.CompilerServices;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.System.Diagnostics.ToolHelp;
using Windows.Win32.System.Threading;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;

namespace Zaslon.Infrastructure.Windows.Processes;

/// <summary>Remembers path and command line of known processes. Not thread-safe.</summary>
public sealed class WindowsProcessCatalog : IProcessCatalog
{
    private const int MaxPathLength = 32_768;

    private Dictionary<ProcessIdentity, ProcessInfo> _known = [];

    public IReadOnlyList<ProcessInfo> List()
    {
        using var snapshot = PInvoke.CreateToolhelp32Snapshot_SafeHandle(CREATE_TOOLHELP_SNAPSHOT_FLAGS.TH32CS_SNAPPROCESS, 0);
        var processes = new List<ProcessInfo>();
        var entry = new PROCESSENTRY32W { dwSize = (uint)Unsafe.SizeOf<PROCESSENTRY32W>() };

        for (var found = PInvoke.Process32FirstW(snapshot, ref entry); found; found = PInvoke.Process32NextW(snapshot, ref entry))
        {
            if (Describe(entry) is { } process)
            {
                processes.Add(process);
            }
        }

        _known = processes.ToDictionary(process => process.Identity);
        return processes;
    }

    private ProcessInfo? Describe(in PROCESSENTRY32W entry)
    {
        var pid = (int)entry.th32ProcessID;
        using var handle = ProcessHandles.OpenForQuery(pid);
        if (handle.IsInvalid || ProcessHandles.GetStartTime(handle) is not { } startedAt)
        {
            return null;
        }

        var identity = new ProcessIdentity(pid, startedAt);
        return IsComplete(identity) ? _known[identity] : Read(identity, entry, handle);
    }

    /// <summary>A process caught while starting has no command line yet, so it is read again.</summary>
    private bool IsComplete(ProcessIdentity identity) =>
        _known.TryGetValue(identity, out var process) && process is { Path: not null, CommandLine: not null };

    private static ProcessInfo Read(ProcessIdentity identity, in PROCESSENTRY32W entry, SafeFileHandle handle) =>
        new(identity, (int)entry.th32ParentProcessID, entry.szExeFile.ToString(), GetPath(handle))
        {
            CommandLine = ProcessCommandLine.Read(handle),
        };

    private static string? GetPath(SafeFileHandle handle)
    {
        Span<char> buffer = new char[MaxPathLength];
        var length = (uint)buffer.Length;
        return PInvoke.QueryFullProcessImageName(handle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer, ref length)
            ? buffer[..(int)length].ToString()
            : null;
    }
}
