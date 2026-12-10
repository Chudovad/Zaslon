using System.Security;
using Microsoft.Win32;
using Zaslon.Application.Abstractions;
using Zaslon.Contracts;

namespace Zaslon.Infrastructure.Windows.Platform;

/// <summary>Only the registry of signed-in users is loaded; others keep an entry that starts nothing.</summary>
internal sealed class WindowsAutostartCleaner : IAutostartCleaner
{
    public IReadOnlyList<string> RemoveAll() =>
        [.. Registry.Users.GetSubKeyNames().Select(TryRemove).OfType<string>()];

    private static string? TryRemove(string user)
    {
        try
        {
            using var key = Registry.Users.OpenSubKey($@"{user}\{ZaslonAutostart.RunKey}", writable: true);
            key?.DeleteValue(ZaslonAutostart.ValueName, throwOnMissingValue: false);
            return null;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            return $"Автозапуск у {user} не убран: {exception.Message}";
        }
    }
}
