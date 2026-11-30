namespace Zaslon.Domain.Programs;

internal static class ExecutableName
{
    private const string Extension = ".exe";

    public static bool AreEqual(string first, string second) =>
        string.Equals(Normalize(first), Normalize(second), StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string name)
    {
        var trimmed = name.Trim();
        return trimmed.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? trimmed[..^Extension.Length] : trimmed;
    }
}
