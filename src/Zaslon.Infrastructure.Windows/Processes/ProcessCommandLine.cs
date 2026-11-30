using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Zaslon.Infrastructure.Windows.Native;

namespace Zaslon.Infrastructure.Windows.Processes;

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
