namespace Zaslon.App.ClaudeData;

/// <summary>Off by default: the archive holds passwords of MCP servers, so the user turns it on.</summary>
internal sealed record BackupOptions(bool IsEnabled, string Folder)
{
    public static BackupOptions Default { get; } = new(
        false, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Claude backup"));
}
