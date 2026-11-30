namespace Kordon.Domain.Programs;

public static class ProgramPresets
{
    /// <summary>Claude desktop together with the Claude Code it ships; both are named claude.exe.</summary>
    public static ProtectedProgram Claude { get; } = new("claude", "Claude",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "claude.exe"),
        new ProcessMatcher(MatchKind.PathPart, @"\WindowsApps\Claude_"),
        new ProcessMatcher(MatchKind.PathPart, @"\AnthropicClaude\"),
        new ProcessMatcher(MatchKind.CommandLinePart, "@anthropic-ai/claude-code"),
        new ProcessMatcher(MatchKind.CommandLinePart, @"@anthropic-ai\claude-code"),
    ]);

    public static ProtectedProgram Cursor { get; } = new("cursor", "Cursor",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "Cursor.exe"),
    ]);

    public static ProtectedProgram ChatGpt { get; } = new("chatgpt", "ChatGPT",
    [
        new ProcessMatcher(MatchKind.ExecutableName, "ChatGPT.exe"),
        new ProcessMatcher(MatchKind.PathPart, @"\WindowsApps\OpenAI.ChatGPT"),
    ]);

    public static IReadOnlyList<ProtectedProgram> All { get; } = [Claude, Cursor, ChatGpt];
}
