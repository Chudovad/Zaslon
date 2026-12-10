using System.Globalization;

namespace Zaslon.App.Texts;

internal static class CountryNames
{
    /// <summary>Regions are named in the language they are combined with.</summary>
    private const string Language = "ru";

    /// <summary>"Германия (DE)", or the code alone when the country is unknown.</summary>
    public static string Describe(string code) =>
        FindName(code) is { } name ? $"{name} ({code})" : code;

    /// <summary>An unknown region is rejected on Windows and named by its own code on macOS.</summary>
    private static string? FindName(string code)
    {
        try
        {
            var name = new RegionInfo($"{Language}-{code}").NativeName;
            return name.Equals(code, StringComparison.OrdinalIgnoreCase) ? null : name;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
