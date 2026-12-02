using Microsoft.Win32;
using Zaslon.Contracts;

namespace Zaslon.Service;

/// <summary>
/// Prepares the removal of Zaslon: lifts all blocks, then removes the window from autostart.
/// If not every block is lifted, the removal has to stop: nothing would be left to lift them with.
/// </summary>
internal sealed class UninstallCommand(ServiceOptions options)
{
    public async Task<int> RunAsync()
    {
        var exitCode = await new UnblockCommand(options).RunAsync();
        if (exitCode == 0)
        {
            RemoveAutostart();
        }

        return exitCode;
    }

    /// <summary>Only the registry of signed-in users is loaded; others keep an entry that starts nothing.</summary>
    private static void RemoveAutostart()
    {
        foreach (var user in Registry.Users.GetSubKeyNames())
        {
            try
            {
                using var key = Registry.Users.OpenSubKey($@"{user}\{ZaslonAutostart.RunKey}", writable: true);
                key?.DeleteValue(ZaslonAutostart.ValueName, throwOnMissingValue: false);
            }
            catch (Exception exception) when (exception is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                Console.WriteLine($"Автозапуск у {user} не убран: {exception.Message}");
            }
        }
    }
}
