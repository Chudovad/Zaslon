using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>Reads kernel values.</summary>
internal static unsafe class Sysctl
{
    public static string ReadString(string name)
    {
        nuint length = 0;
        ThrowIfFailed(LibSystem.SysctlByName(name, null, &length, null, 0));
        var buffer = new byte[(int)length];
        fixed (byte* value = buffer)
        {
            ThrowIfFailed(LibSystem.SysctlByName(name, value, &length, null, 0));
        }

        return Encoding.UTF8.GetString(buffer, 0, (int)length).TrimEnd('\0');
    }

    public static int ReadInt(ReadOnlySpan<int> name)
    {
        int value;
        var length = (nuint)sizeof(int);
        fixed (int* key = name)
        {
            ThrowIfFailed(LibSystem.Sysctl(key, (uint)name.Length, &value, &length, null, 0));
        }

        return value;
    }

    /// <summary>Returns the number of bytes read, or null when the value cannot be read.</summary>
    public static int? TryRead(ReadOnlySpan<int> name, Span<byte> buffer)
    {
        var length = (nuint)buffer.Length;
        fixed (int* key = name)
        fixed (byte* value = buffer)
        {
            return LibSystem.Sysctl(key, (uint)name.Length, value, &length, null, 0) == 0 ? (int)length : null;
        }
    }

    private static void ThrowIfFailed(int result)
    {
        if (result != 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }
}
