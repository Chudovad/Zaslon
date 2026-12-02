namespace Zaslon.Contracts;

/// <summary>Where the window registers itself to start when the user signs in, so that removal can find it.</summary>
public static class ZaslonAutostart
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

#if DEBUG
    public const string ValueName = "Zaslon (отладка)";
#else
    public const string ValueName = "Zaslon";
#endif
}
