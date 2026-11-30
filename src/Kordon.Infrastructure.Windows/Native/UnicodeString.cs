using System.Runtime.InteropServices;

namespace Kordon.Infrastructure.Windows.Native;

/// <summary>UNICODE_STRING of the Windows kernel.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct UnicodeString
{
    public ushort LengthInBytes;
    public ushort MaximumLengthInBytes;
    public char* Buffer;

    public override readonly string ToString() => new(Buffer, 0, LengthInBytes / sizeof(char));
}
