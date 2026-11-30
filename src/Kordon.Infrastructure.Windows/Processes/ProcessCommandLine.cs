using System.Runtime.InteropServices;
using Kordon.Infrastructure.Windows.Native;
using Microsoft.Win32.SafeHandles;

namespace Kordon.Infrastructure.Windows.Processes;

internal static unsafe class ProcessCommandLine
{
    private const int BufferSize = 66 * 1024;

    /// <summary>Returns null when the command line cannot be read.</summary>
    public static string? Read(SafeFileHandle process)
    {
        var buffer = NativeMemory.Alloc(BufferSize);
        try
        {
            var status = NtDll.NtQueryInformationProcess(
                process, NtDll.ProcessCommandLineInformation, buffer, BufferSize, out _);
            return status >= 0 ? ((UnicodeString*)buffer)->ToString() : null;
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }
}
