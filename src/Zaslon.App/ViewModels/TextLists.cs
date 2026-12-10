using Zaslon.App.Texts;
using Zaslon.Domain.Network;

namespace Zaslon.App.ViewModels;

internal static class TextLists
{
    private const int CountryCodeLength = 2;

    private static readonly char[] PathSeparators = ['\\', '/'];

    public static TextListViewModel CreateAddresses() => new(
        text => AddressRange.TryParse(text, out var range) ? range.ToString() : null,
        "Нужен адрес или подсеть, например 203.0.113.7 или 203.0.113.0/24");

    public static TextListViewModel CreateCountries() => new(
        text => text.Length == CountryCodeLength && text.All(char.IsAsciiLetter) ? text.ToUpperInvariant() : null,
        "Нужен код страны из двух латинских букв, например DE",
        CountryNames.Describe);

    public static TextListViewModel CreateExecutables() => new(
        text => text.Length > 0 && text.IndexOfAny(PathSeparators) < 0 ? text : null,
        $"Нужно имя файла без папки, например {PlatformTexts.ExecutableExample}");
}
