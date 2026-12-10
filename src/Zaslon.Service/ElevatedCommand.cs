using System.ComponentModel;
using System.Diagnostics;

namespace Zaslon.Service;

/// <summary>
/// Runs a console command with administrator rights. Windows is asked for them when they are missing,
/// so a plain shortcut is enough to start the command; elsewhere the command has to be run with sudo.
/// A debug service on macOS runs as the user, so its commands need no more rights than the user has.
/// </summary>
internal static class ElevatedCommand
{
    /// <summary>Keeps the window open so that the result can be read.</summary>
    public const string PauseOption = "--pause";

    private const int CancelledByUser = 1223;

    public static async Task<int> RunAsync(string[] args, Func<Task<int>> command)
    {
        if (NeedsPrivileges && !Environment.IsPrivilegedProcess)
        {
            return OperatingSystem.IsWindows() ? RestartElevated(args) : AskForSudo();
        }

        var exitCode = await command();
        if (args.Contains(PauseOption) && !Console.IsInputRedirected)
        {
            Console.WriteLine("Нажмите любую клавишу, чтобы закрыть окно.");
            Console.ReadKey(intercept: true);
        }

        return exitCode;
    }

#if DEBUG
    private static bool NeedsPrivileges => OperatingSystem.IsWindows();
#else
    private static bool NeedsPrivileges => true;
#endif

    private static int AskForSudo()
    {
        Console.WriteLine("Команде нужны права администратора: запустите её через sudo.");
        return 1;
    }

    /// <summary>The elevated copy opens its own window, so this one only waits for it.</summary>
    private static int RestartElevated(string[] args)
    {
        var elevatedArgs = args.Where(arg => arg != PauseOption).Append(PauseOption);
        var startInfo = new ProcessStartInfo(Environment.ProcessPath!)
        {
            Arguments = string.Join(' ', elevatedArgs),
            UseShellExecute = true,
            Verb = "runas",
        };

        try
        {
            using var process = Process.Start(startInfo)!;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == CancelledByUser)
        {
            Console.WriteLine("Команде нужны права администратора.");
            return 1;
        }
    }
}
