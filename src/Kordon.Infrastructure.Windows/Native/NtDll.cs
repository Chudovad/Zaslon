using System.Runtime.InteropServices;

namespace Kordon.Infrastructure.Windows.Native;

/// <summary>ntdll functions that CsWin32 does not cover.</summary>
internal static partial class NtDll
{
    public const int ThreadSuspendCount = 35;

    private const string Library = "ntdll.dll";

    [LibraryImport(Library)]
    public static partial int NtSuspendProcess(SafeHandle process);

    [LibraryImport(Library)]
    public static partial int NtResumeProcess(SafeHandle process);

    [LibraryImport(Library)]
    public static partial int NtQueryInformationThread(
        SafeHandle thread, int informationClass, out uint information, int length, out int returnedLength);
}
