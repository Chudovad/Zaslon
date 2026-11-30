using System.Globalization;

namespace Kordon.App.Texts;

internal static class CountryNames
{
    /// <summary>Regions are named in the language they are combined with.</summary>
    private const string Language = "ru";

    /// <summary>"Германия (DE)", or the code alone when the country is unknown.</summary>
    public static string Describe(string code)
    {
        try
        {
            return $"{new RegionInfo($"{Language}-{code}").NativeName} ({code})";
        }
        catch (ArgumentException)
        {
            return code;
        }
    }
}
