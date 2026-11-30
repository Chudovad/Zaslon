using Kordon.Domain.Network;
using Kordon.Infrastructure.Windows.Network;

namespace Kordon.Infrastructure.Tests;

public sealed class ProxyParserTests
{
    [Theory]
    [InlineData("127.0.0.1:7897", "http://127.0.0.1:7897/")]
    [InlineData("http=1.1.1.1:80;https=127.0.0.1:443", "http://127.0.0.1:443/")]
    [InlineData("http=1.1.1.1:80; socks=127.0.0.1:1080", "socks5://127.0.0.1:1080/")]
    public void Finds_the_proxy_used_for_https(string server, string expected) =>
        Assert.Equal(new Uri(expected), ProxyParser.Parse(true, server, null).Address);

    [Theory]
    [InlineData(false, "127.0.0.1:7897")]
    [InlineData(true, "")]
    public void Disabled_or_empty_proxy_is_direct(bool isEnabled, string server) =>
        Assert.Equal(SystemProxy.Direct, ProxyParser.Parse(isEnabled, server, null));

    [Fact]
    public void Script_is_unsupported() =>
        Assert.True(ProxyParser.Parse(false, null, "http://wpad/wpad.dat").IsUnsupported);

    [Fact]
    public void Proxy_that_cannot_be_understood_is_not_taken_for_direct() =>
        Assert.True(ProxyParser.Parse(true, "ftp=1.1.1.1:21", null).IsUnsupported);
}
