using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace Zaslon.Service;

/// <summary>
/// Runs a console command with administrator rights, asking Windows for them when they are missing.
/// Then a plain shortcut is enough to start the command.
/// </summary>
internal static class ElevatedCommand
{
    /// <summary>Keeps the window open so that the result can be read.</summary>
    public const string PauseOption = "--pause";

    private const int CancelledByUser = 1223;

    public static async Task<int> RunAsync(string[] args, Func<Task<int>> command)
    {
        if (!IsAdministrator())
        {
            return RestartElevated(args);
        }

        var exitCode = await command();
        if (args.Contains(PauseOption) && !Console.IsInputRedirected)
        {
            Console.WriteLine("Нажмите любую клавишу, чтобы закрыть окно.");
            Console.ReadKey(intercept: true);
        }

        return exitCode;
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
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
