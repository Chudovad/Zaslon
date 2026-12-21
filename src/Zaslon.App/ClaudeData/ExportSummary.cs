namespace Zaslon.App.ClaudeData;

/// <param name="Errors">Files that could not be read and are missing from the archive.</param>
internal sealed record ExportSummary(int Files, int Skills, int McpServers, IReadOnlyList<string> Errors);
