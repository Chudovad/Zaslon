using Zaslon.Contracts;

namespace Zaslon.App;

/// <summary>A debug build talks only to the debug service and does not interfere with the installed app.</summary>
internal static class AppProfile
{
    /// <summary>Starts in the tray, without the window.</summary>
    public const string HiddenOption = "--hidden";

#if DEBUG
    public const string Name = "Zaslon (отладка)";

    public const string PipeName = ZaslonPipe.DevelopmentName;
#else
    public const string Name = "Zaslon";

    public const string PipeName = ZaslonPipe.ServiceName;
#endif
}
