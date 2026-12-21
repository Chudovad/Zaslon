using System.Text.Json.Nodes;

namespace Zaslon.App.ClaudeData;

/// <summary>Where Claude Code and Claude Desktop keep the data of one user.</summary>
internal sealed class ClaudeLocations(string home, IReadOnlyList<string> desktopRoots)
{
    public static ClaudeLocations Current { get; } = new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Claude-Data"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "Claude"),
        ]);

    public string Home { get; } = home;

    public string ClaudeFolder => Path.Combine(Home, ".claude");

    public string ConfigFile => Path.Combine(Home, ".claude.json");

    public string PluginsFile => Path.Combine(ClaudeFolder, "plugins", "installed_plugins.json");

    /// <summary>The app folder itself on macOS, its profile folders on Windows.</summary>
    public IEnumerable<string> DesktopProfiles() => desktopRoots
        .Where(Directory.Exists)
        .SelectMany(root => Directory.EnumerateDirectories(root, "claude_*").Prepend(root));

    /// <summary>Folders Claude Code has worked in, from its config file.</summary>
    public static IEnumerable<string> Projects(JsonObject config) =>
        (config["projects"] as JsonObject)?.Select(project => project.Key).Where(Directory.Exists) ?? [];

    /// <summary>The newest installed version of each plugin, with its short name.</summary>
    public IEnumerable<(string Name, string Folder)> Plugins()
    {
        if (ReadJson(PluginsFile)["plugins"] is not JsonObject plugins)
        {
            yield break;
        }

        foreach (var (key, versions) in plugins)
        {
            var folder = versions?.AsArray().LastOrDefault()?["installPath"]?.GetValue<string>();
            if (folder is not null && Directory.Exists(folder))
            {
                yield return (key.Split('@')[0], folder);
            }
        }
    }

    /// <summary>A missing or damaged file reads as empty: the export goes on without it.</summary>
    public static JsonObject ReadJson(string path)
    {
        try
        {
            return File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? [] : [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return [];
        }
    }
}
