using System.Text;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Processes;

/// <summary>
/// Reads the command line from KERN_PROCARGS2: the argument count, the executable path, padding,
/// then the arguments, each ending with a zero byte. Processes of other users need root.
/// The buffer holds the largest command line the kernel allows, so it is kept for the next reads.
/// </summary>
internal static class ProcessArguments
{
    private static readonly Lazy<int> MaxSize =
        new(() => Sysctl.ReadInt([LibSystem.KernelControl, LibSystem.KernelArgMax]));

    [ThreadStatic]
    private static byte[]? _buffer;

    public static string? Read(int pid)
    {
        var buffer = _buffer ??= new byte[MaxSize.Value];
        return Sysctl.TryRead([LibSystem.KernelControl, LibSystem.KernelProcessArgs, pid], buffer) is { } length
            ? Parse(buffer.AsSpan(0, length))
            : null;
    }

    public static string? Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < sizeof(int))
        {
            return null;
        }

        var count = BitConverter.ToInt32(data);
        var rest = SkipZeros(SkipText(data[sizeof(int)..]));
        var arguments = new List<string>(count);
        while (arguments.Count < count && !rest.IsEmpty)
        {
            var end = rest.IndexOf((byte)0);
            var argument = end < 0 ? rest : rest[..end];
            arguments.Add(Encoding.UTF8.GetString(argument));
            rest = end < 0 ? [] : rest[(end + 1)..];
        }

        return string.Join(' ', arguments);
    }

    private static ReadOnlySpan<byte> SkipText(ReadOnlySpan<byte> data)
    {
        var end = data.IndexOf((byte)0);
        return end < 0 ? [] : data[end..];
    }

    private static ReadOnlySpan<byte> SkipZeros(ReadOnlySpan<byte> data)
    {
        var start = data.IndexOfAnyExcept((byte)0);
        return start < 0 ? [] : data[start..];
    }
}
