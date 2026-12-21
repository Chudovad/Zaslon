using System.IO.Compression;
using System.Text.Json.Nodes;
using Zaslon.App.ClaudeData;
using Zaslon.App.ViewModels;

namespace Zaslon.App.Tests;

public sealed class ClaudeBackupTests : IDisposable
{
    private static readonly string LongFolder = "C--Users-me-AppData-Local-Claude-Data-" + new string('x', 160);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "Zaslon.Tests." + Guid.NewGuid().ToString("N"));

    public ClaudeBackupTests() => Directory.CreateDirectory(_root);

    private string Home => Path.Combine(_root, "home");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    internal static ClaudeBackupViewModel CreateViewModel() =>
        new(new ClaudeBackup(Path.Combine(Path.GetTempPath(), "unused.json"), new ClaudeExporter(new ClaudeLocations("missing", []))));

    [Fact]
    public void Archive_keeps_data_and_leaves_out_tokens_and_caches()
    {
        var project = CreateHome();

        var entries = Export().Entries.Select(entry => entry.FullName).ToList();

        Assert.Contains("raw/home/.claude/skills/review/SKILL.md", entries);
        Assert.Contains("raw/home/.claude.json", entries);
        Assert.Contains("raw/home/.claude/plugins/cache/tool/1.0/skills/lint/SKILL.md", entries);
        Assert.Contains($"raw/projects/{project.Replace(":", "").Replace('\\', '/').Trim('/').Replace("/", "__")}/CLAUDE.md", entries);
        Assert.Contains("portable/AGENTS.md", entries);
        Assert.Contains("portable/skills/review/SKILL.md", entries);
        Assert.Contains("portable/skills/lint/SKILL.md", entries);
        Assert.Contains("portable/commands/tool-fix.md", entries);
        Assert.Contains("README.md", entries);
        Assert.DoesNotContain(entries, entry => entry.Contains(".credentials.json") || entry.Contains("/cache/old"));
        Assert.DoesNotContain(entries, entry => entry.Contains("node_modules"));
    }

    [Fact]
    public void Explorer_can_open_archive_with_long_paths()
    {
        CreateHome();

        using var zip = Export();

        Assert.All(zip.Entries, entry => Assert.True(entry.FullName.Length <= ArchiveWriter.MaxNameLength, entry.FullName));
        Assert.Single(zip.Entries, entry => entry.FullName.EndsWith("/session.jsonl", StringComparison.Ordinal));
        Assert.Contains(LongFolder, Read(zip, "README.md"));
    }

    [Fact]
    public void Mcp_servers_of_user_and_projects_reach_every_format()
    {
        CreateHome();

        using var zip = Export();

        var common = JsonNode.Parse(Read(zip, "portable/mcp/mcp.json"))!["mcpServers"]!.AsObject();
        Assert.Equal(["db", "web", "local"], common.Select(server => server.Key));
        Assert.Contains("[mcp_servers.\"local\"]", Read(zip, "portable/mcp/codex-config.toml"));
        Assert.Equal("remote", JsonNode.Parse(Read(zip, "portable/mcp/opencode.json"))!["mcp"]!["web"]!["type"]!.ToString());
    }

    [Fact]
    public void Codex_config_escapes_paths_and_quotes()
    {
        var servers = new JsonObject
        {
            ["db"] = new JsonObject
            {
                ["command"] = "node",
                ["args"] = new JsonArray("C:\\mcp\\db.mjs"),
                ["env"] = new JsonObject { ["PASSWORD"] = "p\"1" },
            },
            ["web"] = new JsonObject { ["url"] = "https://x.test/mcp", ["headers"] = new JsonObject { ["Authorization"] = "Bearer t" } },
        };

        Assert.Equal(
            """
            # Вставить в ~/.codex/config.toml

            [mcp_servers."db"]
            command = "node"
            args = ["C:\\mcp\\db.mjs"]
            env = { "PASSWORD" = "p\"1" }

            [mcp_servers."web"]
            url = "https://x.test/mcp"
            http_headers = { "Authorization" = "Bearer t" }

            """.ReplaceLineEndings("\n"),
            McpConfigs.ToCodex(servers));
        Assert.Equal(
            ["node", "C:\\mcp\\db.mjs"],
            JsonNode.Parse(McpConfigs.ToOpenCode(servers))!["mcp"]!["db"]!["command"]!.AsArray().Select(arg => arg!.ToString()));
    }

    [Fact]
    public async Task New_archive_replaces_the_old_one()
    {
        CreateHome();
        var backup = new ClaudeBackup(Path.Combine(_root, "options.json"), new ClaudeExporter(new ClaudeLocations(Home, [])));
        await backup.SaveOptionsAsync(new BackupOptions(true, Path.Combine(_root, "out")), TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(_root, "out"));
        await File.WriteAllTextAsync(backup.ArchivePath, "old", TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(backup.ArchivePath, DateTime.UtcNow - ClaudeBackup.Period);
        Assert.True(backup.IsDue(DateTime.UtcNow));

        await backup.ExportAsync(TestContext.Current.CancellationToken);

        Assert.Null(backup.Error);
        Assert.False(backup.IsDue(DateTime.UtcNow));
        Assert.Equal([ClaudeBackup.FileName], Directory.GetFiles(Path.Combine(_root, "out")).Select(Path.GetFileName));
        using var zip = ZipFile.OpenRead(backup.ArchivePath);
        Assert.Contains(zip.Entries, entry => entry.FullName == "README.md");
    }

    private static string Read(ZipArchive zip, string entry)
    {
        using var reader = new StreamReader(zip.GetEntry(entry)!.Open());
        return reader.ReadToEnd();
    }

    private ZipArchive Export()
    {
        var stream = new MemoryStream();
        new ClaudeExporter(new ClaudeLocations(Home, [])).Export(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;
        return new ZipArchive(stream);
    }

    /// <returns>The project folder Claude has worked in.</returns>
    private string CreateHome()
    {
        var claude = Path.Combine(Home, ".claude");
        var plugin = Path.Combine(claude, "plugins", "cache", "tool", "1.0");
        var project = Path.Combine(_root, "work", "app");
        Write(Path.Combine(claude, "CLAUDE.md"), "rules");
        Write(Path.Combine(claude, ".credentials.json"), "token");
        Write(Path.Combine(claude, "cache", "old.json"), "{}");
        Write(Path.Combine(claude, "skills", "review", "SKILL.md"), "---\nname: review\n---");
        Write(Path.Combine(claude, "mcp", "db", "node_modules", "x.js"), "x");
        Write(Path.Combine(claude, "projects", LongFolder, new string('s', 40), "session.jsonl"), "{}");
        Write(Path.Combine(claude, "skills-data", Guid.Empty.ToString(), Guid.NewGuid().ToString(), "scripts", "schemas", "ISO-IEC29500-4_2016", "shared-documentPropertiesVariantTypes.xsd"), "<xs/>");
        Write(Path.Combine(plugin, "skills", "lint", "SKILL.md"), "---\nname: lint\n---");
        Write(Path.Combine(plugin, "commands", "fix.md"), "fix");
        Write(Path.Combine(claude, "plugins", "installed_plugins.json"), new JsonObject
        {
            ["plugins"] = new JsonObject { ["tool@market"] = new JsonArray(new JsonObject { ["installPath"] = plugin }) },
        }.ToJsonString());
        Write(Path.Combine(project, "CLAUDE.md"), "project rules");
        Write(Path.Combine(project, ".mcp.json"), """{ "mcpServers": { "local": { "command": "run" } } }""");
        Write(Path.Combine(Home, ".claude.json"), new JsonObject
        {
            ["mcpServers"] = new JsonObject { ["db"] = new JsonObject { ["command"] = "node" } },
            ["projects"] = new JsonObject
            {
                [project] = new JsonObject { ["mcpServers"] = new JsonObject { ["web"] = new JsonObject { ["url"] = "https://x.test" } } },
            },
        }.ToJsonString());
        return project;
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
