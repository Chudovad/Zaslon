using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Zaslon.App.Tray;

/// <summary>
/// Shows the tray menu as a native Windows menu. The Avalonia menu is an ordinary window:
/// it takes the focus on hover and Windows 11 closes the area of hidden icons together with it.
/// </summary>
/// <remarks>
/// shortcut: hooks the Avalonia 12 message window and its tray callback message;
/// if Avalonia changes them, Attach finds nothing and its own menu is shown as before.
/// </remarks>
[SupportedOSPlatform("windows")]
internal static unsafe partial class WindowsTrayMenu
{
    private const string MessageWindowClass = "AvaloniaMessageWindow";
    private const uint TrayCallbackMessage = 0x800;
    private const nint RightButtonUp = 0x205;
    private const int WindowProcIndex = -4;
    private const uint NullMessage = 0;
    private const uint StringItem = 0;
    private const uint GrayedItem = 0x1;
    private const uint PopupItem = 0x10;
    private const uint SeparatorItem = 0x800;
    private const uint RightButtonAndReturnCommand = 0x2 | 0x100;
    private const int ForceDarkMode = 2;
    private const int ForceLightMode = 3;

    private static NativeMenu? s_menu;
    private static nint s_window;
    private static nint s_previousProc;

    /// <summary>Takes over the right click of the tray icon; returns false when the window is not found.</summary>
    public static bool Attach(NativeMenu menu)
    {
        nint window = 0;
        EnumThreadWindows(GetCurrentThreadId(), &FindMessageWindow, (nint)(&window));
        if (window == 0)
        {
            return false;
        }

        s_menu = menu;
        s_previousProc = SetWindowLongPtrW(window, WindowProcIndex, (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&WindowProc);
        s_window = s_previousProc == 0 ? 0 : window;
        return s_window != 0;
    }

    public static void Detach()
    {
        if (s_window != 0)
        {
            SetWindowLongPtrW(s_window, WindowProcIndex, s_previousProc);
            s_window = 0;
        }
    }

    [UnmanagedCallersOnly]
    private static int FindMessageWindow(nint window, nint found)
    {
        var name = stackalloc char[256];
        var length = GetClassNameW(window, name, 256);
        if (!new ReadOnlySpan<char>(name, length).StartsWith(MessageWindowClass, StringComparison.Ordinal))
        {
            return 1;
        }

        *(nint*)found = window;
        return 0;
    }

    [UnmanagedCallersOnly]
    private static nint WindowProc(nint window, uint message, nint wParam, nint lParam)
    {
        if (message == TrayCallbackMessage && lParam == RightButtonUp && s_menu is { } menu)
        {
            Show(window, menu);
            return 0;
        }

        return CallWindowProcW(s_previousProc, window, message, wParam, lParam);
    }

    private static void Show(nint window, NativeMenu menu)
    {
        ApplyTheme();
        var items = new List<NativeMenuItem>();
        var handle = Build(menu, items);
        try
        {
            var position = GetMessagePos();
            // The owner must be in front, or the menu does not close on a click elsewhere.
            SetForegroundWindow(window);
            var id = TrackPopupMenuEx(handle, RightButtonAndReturnCommand, (short)position, (short)(position >> 16), window, 0);
            PostMessageW(window, NullMessage, 0, 0);
            if (id > 0)
            {
                var item = items[id - 1];
                Dispatcher.UIThread.Post(() => item.Command?.Execute(item.CommandParameter));
            }
        }
        finally
        {
            DestroyMenu(handle);
        }
    }

    private static void ApplyTheme()
    {
        // The theme of native menus has no public API; these exports of uxtheme exist since Windows 10 1903.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362))
        {
            return;
        }

        var isDark = Avalonia.Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        SetPreferredAppMode(isDark ? ForceDarkMode : ForceLightMode);
        FlushMenuThemes();
    }

    private static nint Build(NativeMenu menu, List<NativeMenuItem> items)
    {
        var handle = CreatePopupMenu();
        foreach (var entry in menu.Items)
        {
            if (entry is NativeMenuItemSeparator)
            {
                AppendMenuW(handle, SeparatorItem, 0, null);
            }
            else if (entry is NativeMenuItem { IsVisible: true } item)
            {
                Append(handle, item, items);
            }
        }

        return handle;
    }

    private static void Append(nint handle, NativeMenuItem item, List<NativeMenuItem> items)
    {
        var flags = item.IsEnabled ? StringItem : GrayedItem;
        if (item.Menu is { } submenu)
        {
            AppendMenuW(handle, flags | PopupItem, (nuint)Build(submenu, items), item.Header);
            return;
        }

        items.Add(item);
        AppendMenuW(handle, flags, (nuint)items.Count, item.Header);
    }

    [LibraryImport("uxtheme.dll", EntryPoint = "#135")]
    private static partial int SetPreferredAppMode(int mode);

    [LibraryImport("uxtheme.dll", EntryPoint = "#136")]
    private static partial void FlushMenuThemes();

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll")]
    private static partial int EnumThreadWindows(uint threadId, delegate* unmanaged<nint, nint, int> callback, nint state);

    [LibraryImport("user32.dll")]
    private static partial int GetClassNameW(nint window, char* name, int capacity);

    [LibraryImport("user32.dll")]
    private static partial nint SetWindowLongPtrW(nint window, int index, nint value);

    [LibraryImport("user32.dll")]
    private static partial nint CallWindowProcW(nint proc, nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial nint CreatePopupMenu();

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AppendMenuW(nint menu, uint flags, nuint id, string? text);

    [LibraryImport("user32.dll")]
    private static partial int TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint parameters);

    [LibraryImport("user32.dll")]
    private static partial int DestroyMenu(nint menu);

    [LibraryImport("user32.dll")]
    private static partial uint GetMessagePos();

    [LibraryImport("user32.dll")]
    private static partial int SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    private static partial int PostMessageW(nint window, uint message, nint wParam, nint lParam);
}
