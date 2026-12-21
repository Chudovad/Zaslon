using System.IO.Compression;
using System.Text.Json.Nodes;

namespace Zaslon.App.ClaudeData;

/// <summary>
/// Writes everything Claude has gathered on this computer into one zip:
/// raw/ to restore Claude, portable/ to move to other agents such as Codex or OpenCode.
/// </summary>
internal sealed class ClaudeExporter(ClaudeLocations locations)
{
    private static readonly string[] DesktopItems =
    [
        "claude_desktop_config.json", "ccd-session-presets.json", "claude-code-sessions",
        "local-agent-mode-sessions", "design", "ssh_configs.json",
    ];

    private static readonly string[] ProjectFiles = ["CLAUDE.md", "CLAUDE.local.md", "AGENTS.md", ".mcp.json"];

    public ExportSummary Export(Stream output, CancellationToken cancellationToken)
    {
        using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        var archive = new ArchiveWriter(zip);
        archive.Skip(Path.Combine(locations.ClaudeFolder, "cache"));
        var config = ClaudeLocations.ReadJson(locations.ConfigFile);
        var projects = ClaudeLocations.Projects(config).ToList();

        AddRaw(archive, projects, cancellationToken);
        var skills = AddSkills(archive, cancellationToken);
        AddMemory(archive, cancellationToken);
        var servers = CollectMcp(config, projects);
        archive.AddText("portable/mcp/mcp.json", McpConfigs.ToCommon(servers));
        archive.AddText("portable/mcp/codex-config.toml", McpConfigs.ToCodex(servers));
        archive.AddText("portable/mcp/opencode.json", McpConfigs.ToOpenCode(servers));

        var summary = new ExportSummary(archive.Count + 1, skills.Count, servers.Count, archive.Errors);
        archive.AddText("README.md", ExportReadme.Build(summary, archive.Renamed));
        return summary;
    }

    private void AddRaw(ArchiveWriter archive, List<string> projects, CancellationToken cancellationToken)
    {
        archive.AddTree(locations.ClaudeFolder, "raw/home/.claude", cancellationToken);
        archive.AddTree(locations.ConfigFile, "raw/home/.claude.json", cancellationToken);
        foreach (var profile in locations.DesktopProfiles())
        {
            foreach (var item in DesktopItems)
            {
                archive.AddTree(Path.Combine(profile, item), $"raw/desktop/{item}", cancellationToken);
            }
        }

        foreach (var project in projects.Where(project => !SamePath(project, locations.Home)))
        {
            var entry = $"raw/projects/{FolderName(project)}";
            foreach (var file in ProjectFiles)
            {
                archive.AddTree(Path.Combine(project, file), $"{entry}/{file}", cancellationToken);
            }

            archive.AddTree(Path.Combine(project, ".claude"), $"{entry}/.claude", cancellationToken);
        }

        archive.AddTree(Path.Combine(locations.ClaudeFolder, "CLAUDE.md"), "portable/AGENTS.md", cancellationToken);
    }

    /// <summary>Folders with SKILL.md are the Agent Skills format that Codex, OpenCode and others read.</summary>
    private List<string> AddSkills(ArchiveWriter archive, CancellationToken cancellationToken)
    {
        var sources = locations.Plugins()
            .Select(plugin => Path.Combine(plugin.Folder, "skills"))
            .Prepend(Path.Combine(locations.ClaudeFolder, "skills"));
        var taken = new List<string>();
        foreach (var skill in sources.Where(Directory.Exists).SelectMany(Directory.EnumerateDirectories).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(skill);
            if (!File.Exists(Path.Combine(skill, "SKILL.md")))
            {
                continue;
            }

            if (taken.Contains(name))
            {
                archive.Errors.Add($"Скилл {skill} пропущен: скилл с таким именем уже есть");
                continue;
            }

            taken.Add(name);
            archive.AddTree(skill, $"portable/skills/{name}", cancellationToken);
        }

        foreach (var (plugin, folder) in locations.Plugins())
        {
            foreach (var kind in new[] { "commands", "agents" })
            {
                var source = Path.Combine(folder, kind);
                foreach (var file in Directory.Exists(source) ? Directory.EnumerateFiles(source, "*.md") : [])
                {
                    archive.AddFile(file, $"portable/{kind}/{plugin}-{Path.GetFileName(file)}");
                }
            }
        }

        return taken;
    }

    private void AddMemory(ArchiveWriter archive, CancellationToken cancellationToken)
    {
        var projects = Path.Combine(locations.ClaudeFolder, "projects");
        foreach (var memory in Directory.Exists(projects) ? Directory.EnumerateDirectories(projects) : [])
        {
            var folder = Path.Combine(memory, "memory");
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
            {
                archive.AddTree(folder, $"portable/memory/{Path.GetFileName(memory)}", cancellationToken);
            }
        }
    }

    /// <summary>Servers of the user, of each project in the config and of each project's .mcp.json.</summary>
    private static JsonObject CollectMcp(JsonObject config, List<string> projects)
    {
        var servers = new JsonObject();
        var sources = new List<JsonNode?> { config["mcpServers"] };
        sources.AddRange((config["projects"] as JsonObject)?.Select(project => project.Value?["mcpServers"]) ?? []);
        sources.AddRange(projects.Select(project => ClaudeLocations.ReadJson(Path.Combine(project, ".mcp.json"))["mcpServers"]));
        foreach (var (name, server) in sources.OfType<JsonObject>().SelectMany(source => source))
        {
            servers[name] = server?.DeepClone();
        }

        return servers;
    }

    private static string FolderName(string path) =>
        path.Replace(":", string.Empty, StringComparison.Ordinal).Replace('\\', '/').Trim('/').Replace("/", "__", StringComparison.Ordinal);

    private static bool SamePath(string first, string second) =>
        string.Equals(Path.GetFullPath(first).TrimEnd('\\', '/'), Path.GetFullPath(second).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
}
