using System.Runtime.InteropServices;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>Functions of libSystem, the C library of macOS.</summary>
internal static unsafe partial class LibSystem
{
    public const int SignalStop = 17;
    public const int SignalContinue = 19;

    public const int ProcessBsdInfo = 3;
    public const int MaxPathSize = 4 * 1024;

    public const int KernelControl = 1;
    public const int KernelArgMax = 8;
    public const int KernelProcessArgs = 49;

    /// <summary>Runs on, also while the computer sleeps.</summary>
    public const int ClockMonotonicRaw = 4;

    /// <summary>Stands still while the computer sleeps.</summary>
    public const int ClockUptimeRaw = 8;

    private const string Library = "/usr/lib/libSystem.dylib";

    [LibraryImport(Library, EntryPoint = "kill", SetLastError = true)]
    public static partial int Kill(int pid, int signal);

    /// <summary>Returns the number of PIDs; with no buffer, how many there are about to be.</summary>
    [LibraryImport(Library, EntryPoint = "proc_listallpids", SetLastError = true)]
    public static partial int ListAllPids(int* buffer, int bufferSize);

    /// <summary>Returns the number of bytes written, 0 on failure.</summary>
    [LibraryImport(Library, EntryPoint = "proc_pidinfo", SetLastError = true)]
    public static partial int GetProcessInfo(int pid, int flavor, ulong argument, void* buffer, int bufferSize);

    /// <summary>Returns the length of the path, 0 on failure.</summary>
    [LibraryImport(Library, EntryPoint = "proc_pidpath", SetLastError = true)]
    public static partial int GetProcessPath(int pid, byte* buffer, uint bufferSize);

    [LibraryImport(Library, EntryPoint = "sysctl", SetLastError = true)]
    public static partial int Sysctl(int* name, uint nameLength, void* value, nuint* valueLength, void* newValue, nuint newLength);

    [LibraryImport(Library, EntryPoint = "sysctlbyname", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
    public static partial int SysctlByName(string name, void* value, nuint* valueLength, void* newValue, nuint newLength);

    [LibraryImport(Library, EntryPoint = "getpeereid", SetLastError = true)]
    public static partial int GetPeerId(nint socket, out uint userId, out uint groupId);

    [LibraryImport(Library, EntryPoint = "getuid")]
    public static partial uint GetUserId();

    /// <summary>Returns 0 when there is no such interface.</summary>
    [LibraryImport(Library, EntryPoint = "if_nametoindex", StringMarshalling = StringMarshalling.Utf8)]
    public static partial uint GetInterfaceIndex(string name);

    [LibraryImport(Library, EntryPoint = "clock_gettime_nsec_np")]
    public static partial ulong GetClockNanoseconds(int clock);
}
