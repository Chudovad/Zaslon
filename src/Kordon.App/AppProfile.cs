using Kordon.Contracts;

namespace Kordon.App;

/// <summary>A debug build talks only to the debug service and does not interfere with the installed app.</summary>
internal static class AppProfile
{
    /// <summary>Starts in the tray, without the window.</summary>
    public const string HiddenOption = "--hidden";

#if DEBUG
    public const string Name = "Kordon (отладка)";

    public const string PipeName = KordonPipe.DevelopmentName;
#else
    public const string Name = "Kordon";

    public const string PipeName = KordonPipe.ServiceName;
#endif
}
