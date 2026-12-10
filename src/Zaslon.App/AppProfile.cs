using Zaslon.Contracts;

namespace Zaslon.App;

/// <summary>A debug build talks only to the debug service and does not interfere with the installed app.</summary>
internal static class AppProfile
{
    /// <summary>Starts in the tray, without the window.</summary>
    public const string HiddenOption = "--hidden";

#if DEBUG
    public const string Name = "Zaslon (отладка)";

    public static ServiceAddress Service => ServiceAddress.Development;
#else
    public const string Name = "Zaslon";

    public static ServiceAddress Service => ServiceAddress.Installed;
#endif
}
