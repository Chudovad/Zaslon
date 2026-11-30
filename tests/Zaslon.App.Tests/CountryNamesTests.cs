using Zaslon.App.Texts;

namespace Zaslon.App.Tests;

public sealed class CountryNamesTests
{
    [Theory]
    [InlineData("DE", "Германия (DE)")]
    [InlineData("T1", "T1")]
    public void Country_is_named_in_Russian(string code, string expected) =>
        Assert.Equal(expected, CountryNames.Describe(code));
}
