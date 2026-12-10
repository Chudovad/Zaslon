using System.Runtime.InteropServices;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>Functions of CoreFoundation used to read values of SystemConfiguration.</summary>
internal static unsafe partial class CoreFoundation
{
    public const uint Utf8Encoding = 0x08000100;
    public const int NumberInt32Type = 3;

    private const string Library = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    [LibraryImport(Library, EntryPoint = "CFRelease")]
    public static partial void Release(nint value);

    [LibraryImport(Library, EntryPoint = "CFGetTypeID")]
    public static partial nuint GetTypeId(nint value);

    [LibraryImport(Library, EntryPoint = "CFStringGetTypeID")]
    public static partial nuint GetStringTypeId();

    [LibraryImport(Library, EntryPoint = "CFNumberGetTypeID")]
    public static partial nuint GetNumberTypeId();

    [LibraryImport(Library, EntryPoint = "CFArrayGetTypeID")]
    public static partial nuint GetArrayTypeId();

    [LibraryImport(Library, EntryPoint = "CFDictionaryGetTypeID")]
    public static partial nuint GetDictionaryTypeId();

    [LibraryImport(Library, EntryPoint = "CFStringCreateWithCString", StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint CreateString(nint allocator, string value, uint encoding);

    [LibraryImport(Library, EntryPoint = "CFStringGetLength")]
    public static partial nint GetStringLength(nint value);

    [LibraryImport(Library, EntryPoint = "CFStringGetMaximumSizeForEncoding")]
    public static partial nint GetMaximumSize(nint length, uint encoding);

    [LibraryImport(Library, EntryPoint = "CFStringGetCString")]
    public static partial byte GetCString(nint value, byte* buffer, nint bufferSize, uint encoding);

    [LibraryImport(Library, EntryPoint = "CFNumberGetValue")]
    public static partial byte GetNumber(nint value, int type, int* result);

    [LibraryImport(Library, EntryPoint = "CFDictionaryGetValue")]
    public static partial nint GetDictionaryValue(nint dictionary, nint key);

    [LibraryImport(Library, EntryPoint = "CFArrayGetCount")]
    public static partial nint GetArrayCount(nint array);

    [LibraryImport(Library, EntryPoint = "CFArrayGetValueAtIndex")]
    public static partial nint GetArrayValue(nint array, nint index);
}
