namespace Zaslon.App.Services;

/// <summary>Only one copy of the app runs for a user; a second one asks the first to show its window.</summary>
internal static class SingleInstance
{
    /// <summary>Returns null when another copy is running.</summary>
    public static ISingleInstance? TryAcquire(string name) => OperatingSystem.IsWindows()
        ? PipeSingleInstance.TryAcquire(name)
        : SocketSingleInstance.TryAcquire(name);

    public static void ShowRunning(string name)
    {
        if (OperatingSystem.IsWindows())
        {
            PipeSingleInstance.ShowRunning(name);
        }
        else
        {
            SocketSingleInstance.ShowRunning(name);
        }
    }
}
