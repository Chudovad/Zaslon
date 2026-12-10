namespace Zaslon.Contracts;

/// <summary>Where the window registers itself to start when the user signs in, so that removal can find it.</summary>
public static class ZaslonAutostart
{
    /// <summary>Windows: a value of this key in the registry of the user.</summary>
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>macOS: a launch agent in this folder of the home folder.</summary>
    public const string LaunchAgentFolder = "Library/LaunchAgents";

#if DEBUG
    public const string ValueName = "Zaslon (отладка)";

    public const string LaunchAgentLabel = "io.github.chudovad.zaslon.app.dev";
#else
    public const string ValueName = "Zaslon";

    public const string LaunchAgentLabel = "io.github.chudovad.zaslon.app";
#endif

    public const string LaunchAgentFile = LaunchAgentLabel + ".plist";
}
