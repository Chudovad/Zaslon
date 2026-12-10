using System.Text;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>An owned CoreFoundation object, released on dispose. Reads values without taking ownership of them.</summary>
internal sealed unsafe class CFObject : IDisposable
{
    private CFObject(nint handle) => Handle = handle;

    public nint Handle { get; private set; }

    public bool IsNull => Handle == 0;

    /// <summary>Takes ownership of an object returned by a Create or Copy function.</summary>
    public static CFObject Own(nint handle) => new(handle);

    public static CFObject String(string value) =>
        Own(CoreFoundation.CreateString(0, value, CoreFoundation.Utf8Encoding));

    public static string? ReadString(nint value)
    {
        if (value == 0 || CoreFoundation.GetTypeId(value) != CoreFoundation.GetStringTypeId())
        {
            return null;
        }

        var size = CoreFoundation.GetMaximumSize(CoreFoundation.GetStringLength(value), CoreFoundation.Utf8Encoding) + 1;
        var buffer = new byte[size];
        fixed (byte* text = buffer)
        {
            if (CoreFoundation.GetCString(value, text, size, CoreFoundation.Utf8Encoding) == 0)
            {
                return null;
            }
        }

        return Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0));
    }

    public static int? ReadInt(nint value)
    {
        if (value == 0 || CoreFoundation.GetTypeId(value) != CoreFoundation.GetNumberTypeId())
        {
            return null;
        }

        int result;
        return CoreFoundation.GetNumber(value, CoreFoundation.NumberInt32Type, &result) != 0 ? result : null;
    }

    /// <summary>The value belongs to the dictionary: it lives as long as the dictionary does.</summary>
    public nint Get(string key)
    {
        if (IsNull || CoreFoundation.GetTypeId(Handle) != CoreFoundation.GetDictionaryTypeId())
        {
            return 0;
        }

        using var name = String(key);
        return CoreFoundation.GetDictionaryValue(Handle, name.Handle);
    }

    public string? GetString(string key) => ReadString(Get(key));

    public int? GetInt(string key) => ReadInt(Get(key));

    public IReadOnlyList<nint> Items()
    {
        if (IsNull || CoreFoundation.GetTypeId(Handle) != CoreFoundation.GetArrayTypeId())
        {
            return [];
        }

        var count = CoreFoundation.GetArrayCount(Handle);
        var items = new nint[count];
        for (nint index = 0; index < count; index++)
        {
            items[index] = CoreFoundation.GetArrayValue(Handle, index);
        }

        return items;
    }

    public void Dispose()
    {
        if (Handle != 0)
        {
            CoreFoundation.Release(Handle);
            Handle = 0;
        }
    }
}
