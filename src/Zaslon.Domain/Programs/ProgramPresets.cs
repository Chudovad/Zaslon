namespace Zaslon.Domain.Programs;

/// <summary>
/// Each preset carries matchers for Windows and macOS: paths of one platform never occur on the other.
/// On macOS a match by the bundle folder also covers the helper apps inside it.
/// </summary>
public static class ProgramPresets
{
    private const string WindowsApps = "WindowsApps";

    /// <summary>Claude desktop together with the Claude Code it ships; both are named claude.exe.</summary>
    public static ProtectedProgram Claude { get; } = new("claude", "Claude",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "claude.exe"),
        new ProcessMatcher(MatchKind.PathPart, @"\WindowsApps\Claude_"),
        new ProcessMatcher(MatchKind.PathPart, @"\AnthropicClaude\"),
        new ProcessMatcher(MatchKind.PathPart, "/Claude.app/"),
        new ProcessMatcher(MatchKind.PathPart, "/.local/share/claude/versions/"),
        new ProcessMatcher(MatchKind.CommandLinePart, "@anthropic-ai/claude-code"),
        new ProcessMatcher(MatchKind.CommandLinePart, @"@anthropic-ai\claude-code"),
    ])
    {
        InstallFolders =
        [
            new InstallFolder(InstallRoot.ProgramFiles, WindowsApps, "Claude_*"),
            new InstallFolder(InstallRoot.LocalAppData, "Claude-Data", "*"),
            new InstallFolder(InstallRoot.LocalAppData, string.Empty, "AnthropicClaude"),
        ],
    };

    public static ProtectedProgram Cursor { get; } = new("cursor", "Cursor",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "Cursor.exe"),
        new ProcessMatcher(MatchKind.PathPart, "/Cursor.app/"),
    ])
    {
        InstallFolders = [new InstallFolder(InstallRoot.LocalAppData, "Programs", "cursor")],
    };

    public static ProtectedProgram ChatGpt { get; } = new("chatgpt", "ChatGPT",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "ChatGPT.exe"),
        new ProcessMatcher(MatchKind.PathPart, @"\WindowsApps\OpenAI.ChatGPT"),
        new ProcessMatcher(MatchKind.PathPart, "/ChatGPT.app/"),
    ])
    {
        InstallFolders = [new InstallFolder(InstallRoot.ProgramFiles, WindowsApps, "OpenAI.ChatGPT*")],
    };

    public static IReadOnlyList<ProtectedProgram> All { get; } = [Claude, Cursor, ChatGpt];
}
