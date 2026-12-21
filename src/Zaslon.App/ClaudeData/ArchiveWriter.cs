using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Zaslon.App.ClaudeData;

/// <summary>Writes files into a zip that Windows Explorer can open, skipping caches and sign-in tokens.</summary>
internal sealed class ArchiveWriter(ZipArchive zip)
{
    /// <summary>Explorer refuses the whole archive when one name is close to 260 characters.</summary>
    public const int MaxNameLength = 200;

    /// <summary>Four letters, a tilde and eight letters of a hash.</summary>
    private const int ShortFolderLength = 13;

    /// <summary>Caches, telemetry and temporary files rebuild themselves or are of no use elsewhere.</summary>
    private static readonly HashSet<string> SkippedFolders =
    [
        "node_modules", ".git", "shell-snapshots", "session-env", "telemetry", "statsig", "debug", "file-history",
        "marketplaces", "worktrees", "Cache", "Code Cache", "GPUCache", "GrShaderCache", "Shared Dictionary",
        "Partitions", "vm_bundles", "claude-code-vm",
    ];

    /// <summary>Sign-in tokens are useless after a ban and dangerous if leaked.</summary>
    private static readonly HashSet<string> SkippedFiles =
    [
        ".credentials.json", "buddy-tokens.json", "ssh-remembered-passwords.json",
        "plugin-directory-cache-v2.json", "mcp-needs-auth-cache.json",
    ];

    private readonly HashSet<string> _skippedPaths = [];

    public int Count { get; private set; }

    public List<string> Errors { get; } = [];

    /// <summary>Long folder names and the short ones they were written under.</summary>
    public SortedDictionary<string, string> Renamed { get; } = new(StringComparer.Ordinal);

    /// <summary>Skips a folder by its full path rather than by name, which may be needed elsewhere.</summary>
    public void Skip(string path) => _skippedPaths.Add(Path.GetFullPath(path));

    public void AddTree(string source, string entry, CancellationToken cancellationToken)
    {
        if (File.Exists(source))
        {
            AddFileUnlessSkipped(source, entry);
            return;
        }

        if (!Directory.Exists(source) || _skippedPaths.Contains(Path.GetFullPath(source)))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddFileUnlessSkipped(file, $"{entry}/{Path.GetFileName(file)}");
        }

        foreach (var folder in Directory.EnumerateDirectories(source).Where(folder => !SkippedFolders.Contains(Path.GetFileName(folder))))
        {
            AddTree(folder, $"{entry}/{Path.GetFileName(folder)}", cancellationToken);
        }
    }

    public void AddFile(string source, string entry)
    {
        try
        {
            zip.CreateEntryFromFile(source, Shorten(entry), CompressionLevel.Optimal);
            Count++;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A busy or forbidden file must not stop the whole export.
            Errors.Add($"{source}: {exception.Message}");
        }
    }

    public void AddText(string entry, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(entry, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        writer.Write(text);
        Count++;
    }

    private static bool IsSkipped(string file)
    {
        var name = Path.GetFileName(file);
        return SkippedFiles.Contains(name) || name.Contains(".credentials.json", StringComparison.Ordinal);
    }

    private void AddFileUnlessSkipped(string source, string entry)
    {
        if (!IsSkipped(source))
        {
            AddFile(source, entry);
        }
    }

    /// <summary>Shortens the longest folders first, so that most names stay readable.</summary>
    internal string Shorten(string entry)
    {
        var parts = entry.Split('/');
        while (string.Join('/', parts).Length > MaxNameLength)
        {
            var longest = parts[..^1].Select((part, index) => (part, index)).Where(item => item.part.Length > ShortFolderLength)
                .OrderByDescending(item => item.part.Length).Select(item => item.index).DefaultIfEmpty(-1).First();
            if (longest < 0)
            {
                break;
            }

            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(parts[longest])))[..8];
            Renamed[parts[longest]] = $"{parts[longest][..4]}~{hash}";
            parts[longest] = Renamed[parts[longest]];
        }

        return string.Join('/', parts);
    }
}
