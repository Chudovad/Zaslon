namespace Zaslon.Domain.Programs;

/// <summary>
/// Compares executable names across platforms: "claude.exe" on Windows and "claude" on macOS are one name.
/// </summary>
internal static class ExecutableName
{
    private const string Extension = ".exe";

    private static readonly char[] Separators = ['\\', '/'];

    public static bool AreEqual(string first, string second) =>
        string.Equals(Normalize(first), Normalize(second), StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string name)
    {
        var trimmed = name.Trim();
        return trimmed.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? trimmed[..^Extension.Length] : trimmed;
    }

    /// <summary>Takes the name from a path of either platform, whatever platform runs the code.</summary>
    public static string FromPath(string path) => path[(path.LastIndexOfAny(Separators) + 1)..];
}
