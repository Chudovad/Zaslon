using System.Runtime.InteropServices;

namespace Kordon.Infrastructure.Windows.Firewall;

/// <summary>Unmanaged memory that lives until the arena is disposed.</summary>
internal sealed unsafe class NativeArena : IDisposable
{
    private readonly List<nint> _blocks = [];

    public T* Store<T>(T value) where T : unmanaged => Store(new ReadOnlySpan<T>(in value));

    public T* Store<T>(ReadOnlySpan<T> values) where T : unmanaged
    {
        var block = (T*)NativeMemory.Alloc((nuint)values.Length, (nuint)sizeof(T));
        _blocks.Add((nint)block);
        values.CopyTo(new Span<T>(block, values.Length));
        return block;
    }

    /// <summary>Stores a null-terminated string.</summary>
    public char* StoreText(string text) => Store<char>(text + char.MinValue);

    public void Dispose()
    {
        foreach (var block in _blocks)
        {
            NativeMemory.Free((void*)block);
        }

        _blocks.Clear();
    }
}
