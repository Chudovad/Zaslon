using Zaslon.Application.Abstractions;
using Zaslon.Contracts;

namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>Removes the launch agent of the window from the home folder of every user.</summary>
internal sealed class MacAutostartCleaner : IAutostartCleaner
{
    private const string UsersFolder = "/Users";

    public IReadOnlyList<string> RemoveAll() =>
        [.. Directory.EnumerateDirectories(UsersFolder).Select(TryRemove).OfType<string>()];

    private static string? TryRemove(string home)
    {
        var path = Path.Combine(home, ZaslonAutostart.LaunchAgentFolder, ZaslonAutostart.LaunchAgentFile);
        try
        {
            File.Delete(path);
            return null;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return $"Автозапуск в {home} не убран: {exception.Message}";
        }
    }
}
