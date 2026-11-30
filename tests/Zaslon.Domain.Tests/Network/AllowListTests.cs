using System.Net;
using Zaslon.Domain.Network;

namespace Zaslon.Domain.Tests.Network;

public sealed class AllowListTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7", true)]
    [InlineData("203.0.113.7", "203.0.113.8", false)]
    [InlineData("203.0.113.77/24", "203.0.113.8", true)]
    [InlineData("203.0.113.0/24", "203.0.114.1", false)]
    [InlineData("0.0.0.0/0", "198.51.100.1", true)]
    [InlineData("2001:db8::5/32", "2001:db8:1::1", true)]
    [InlineData("2001:db8::/32", "203.0.113.1", false)]
    public void Range_contains_its_addresses(string range, string address, bool expected) =>
        Assert.Equal(expected, AddressRange.Parse(range).Contains(IPAddress.Parse(address)));

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("example.com")]
    [InlineData("203.0.113.0/33")]
    [InlineData("203.0.113.0/-1")]
    [InlineData("203.0.113.0/24/1")]
    [InlineData("203.0.113.0/")]
    public void Invalid_text_is_rejected(string? text) => Assert.False(AddressRange.TryParse(text, out _));

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("203.0.113.7/24", "203.0.113.0/24")]
    public void Text_round_trips_in_normal_form(string text, string expected) =>
        Assert.Equal(expected, AddressRange.Parse(text).ToString());

    [Theory]
    [InlineData("203.0.113.1", "US", true)]
    [InlineData("198.51.100.1", "de", true)]
    [InlineData("198.51.100.1", "US", false)]
    [InlineData("198.51.100.1", null, false)]
    public void Address_or_country_is_enough(string address, string? country, bool expected)
    {
        var allowList = new AllowList([AddressRange.Parse("203.0.113.0/24")], ["DE"]);

        Assert.Equal(expected, allowList.Allows(IPAddress.Parse(address), country));
    }

    [Fact]
    public void Empty_list_allows_nothing() =>
        Assert.False(AllowList.Empty.Allows(IPAddress.Parse("203.0.113.1"), "DE"));
}
