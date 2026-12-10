namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>Names of the jobs Zaslon gives to launchd; the installer uses the same ones.</summary>
public static class LaunchdLabels
{
    private const string Prefix = "io.github.chudovad.";

    /// <summary>"Zaslon" is the installed daemon, "Zaslon.Dev" a debug one that launchd does not know.</summary>
    public static string Daemon(string serviceName) => Prefix + serviceName.ToLowerInvariant();
}
