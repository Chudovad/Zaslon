namespace Zaslon.App.ViewModels;

/// <summary>Lists edited as text, one item per line.</summary>
internal static class Lines
{
    public static string Join(IEnumerable<string> items) => string.Join(Environment.NewLine, items);

    public static IReadOnlyList<string> Split(string text) =>
        text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
