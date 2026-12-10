using System.Runtime.InteropServices;

namespace Zaslon.Infrastructure.MacOS.Native;

/// <summary>Functions of SystemConfiguration: the network settings that configd keeps.</summary>
internal static partial class SystemConfiguration
{
    private const string Library = "/System/Library/Frameworks/SystemConfiguration.framework/SystemConfiguration";

    /// <summary>Returns an owned dictionary, or 0.</summary>
    [LibraryImport(Library, EntryPoint = "SCDynamicStoreCopyProxies")]
    public static partial nint CopyProxies(nint store);

    /// <summary>Returns an owned store, or 0. Without a callback the store only answers questions.</summary>
    [LibraryImport(Library, EntryPoint = "SCDynamicStoreCreate")]
    public static partial nint CreateStore(nint allocator, nint name, nint callback, nint context);

    /// <summary>Returns an owned array of keys matching a regular expression, or 0.</summary>
    [LibraryImport(Library, EntryPoint = "SCDynamicStoreCopyKeyList")]
    public static partial nint CopyKeys(nint store, nint pattern);

    /// <summary>Returns an owned value, or 0.</summary>
    [LibraryImport(Library, EntryPoint = "SCDynamicStoreCopyValue")]
    public static partial nint CopyValue(nint store, nint key);
}
