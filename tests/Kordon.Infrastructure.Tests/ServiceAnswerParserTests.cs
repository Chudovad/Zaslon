using System.Net.Sockets;
using Kordon.Infrastructure.Network;

namespace Kordon.Infrastructure.Tests;

public sealed class ServiceAnswerParserTests
{
    [Theory]
    [InlineData("203.0.113.1\n", "203.0.113.1", null)]
    [InlineData("{\"ip\":\"203.0.113.1\",\"country\":\"de\"}", "203.0.113.1", "DE")]
    [InlineData("{\"ip\":\"203.0.113.1\",\"country\":\"Germany\"}", "203.0.113.1", null)]
    [InlineData("fl=1\nip=203.0.113.1\nloc=DE\ntls=TLSv1.3", "203.0.113.1", "DE")]
    [InlineData("2001:db8::1", null, null)]
    [InlineData("<!DOCTYPE html><html lang=\"en\">", null, null)]
    [InlineData("{broken", null, null)]
    [InlineData("", null, null)]
    public void Understands_known_formats_and_rejects_the_rest(string body, string? address, string? country)
    {
        var answer = ServiceAnswerParser.Parse("https://service", body, AddressFamily.InterNetwork);

        Assert.Equal(address, answer.Address?.ToString());
        Assert.Equal(country, answer.Country);
    }

    [Fact]
    public void Accepts_any_family_when_unspecified() =>
        Assert.NotNull(ServiceAnswerParser.Parse("https://service", "2001:db8::1", AddressFamily.Unspecified).Address);
}
