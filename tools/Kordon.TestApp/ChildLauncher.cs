using System.Diagnostics;

namespace Kordon.TestApp;

internal static class ChildLauncher
{
    private const string RenamedExecutable = "Kordon.TestChild.exe";

    public static void Launch(TestAppOptions options)
    {
        if (options.Depth <= 0)
        {
            return;
        }

        var startInfo = new ProcessStartInfo(GetExecutable(options), GetArguments(options)) { UseShellExecute = false };
        Process.Start(startInfo)?.Dispose();
    }

    private static string GetExecutable(TestAppOptions options)
    {
        var current = Environment.ProcessPath!;
        if (!options.RenameChildren || Path.GetFileName(current) == RenamedExecutable)
        {
            return current;
        }

        // The apphost finds Kordon.TestApp.dll by the name embedded in it, so a renamed copy still works.
        var renamed = Path.Combine(AppContext.BaseDirectory, RenamedExecutable);
        File.Copy(current, renamed, overwrite: true);
        return renamed;
    }

    private static IEnumerable<string> GetArguments(TestAppOptions options)
    {
        yield return "--depth";
        yield return (options.Depth - 1).ToString();

        if (options.Offline)
        {
            yield return "--offline";
        }

        if (options.Seconds is { } seconds)
        {
            yield return "--seconds";
            yield return seconds.ToString();
        }

        if (options.LogPath is { } logPath)
        {
            yield return "--log";
            yield return logPath;
        }
    }
}
