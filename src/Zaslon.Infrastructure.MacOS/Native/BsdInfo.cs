using System.Runtime.InteropServices;
using System.Text;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>struct proc_bsdinfo of libproc.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct BsdInfo
{
    public const uint StatusStopped = 4;
    public const uint StatusZombie = 5;

    private const int CommandLength = 16;

    public uint Flags;
    public uint Status;
    public uint ExitStatus;
    public uint Pid;
    public uint ParentPid;
    public uint UserId;
    public uint GroupId;
    public uint RealUserId;
    public uint RealGroupId;
    public uint SavedUserId;
    public uint SavedGroupId;
    public uint Reserved;
    public fixed byte Command[CommandLength];
    public fixed byte Name[2 * CommandLength];
    public uint OpenFiles;
    public uint ProcessGroupId;
    public uint JobControlCount;
    public uint TerminalDevice;
    public uint TerminalProcessGroupId;
    public int Nice;
    public ulong StartSeconds;
    public ulong StartMicroseconds;

    public readonly DateTimeOffset StartedAt =>
        DateTimeOffset.FromUnixTimeSeconds((long)StartSeconds).AddTicks((long)StartMicroseconds * TimeSpan.TicksPerMicrosecond);

    /// <summary>Up to 32 bytes of the executable name; the full name comes from the path.</summary>
    public readonly string ShortName
    {
        get
        {
            fixed (byte* name = Name)
            {
                var length = new ReadOnlySpan<byte>(name, 2 * CommandLength).IndexOf((byte)0);
                return Encoding.UTF8.GetString(name, length < 0 ? 2 * CommandLength : length);
            }
        }
    }
}
