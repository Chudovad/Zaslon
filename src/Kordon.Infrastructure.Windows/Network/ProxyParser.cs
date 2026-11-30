using Kordon.Domain.Network;

namespace Kordon.Infrastructure.Windows.Network;

/// <summary>Understands "host:port" and "http=host:port;https=host:port;socks=host:port".</summary>
public static class ProxyParser
{
    private static readonly (string Key, string Scheme)[] Preference = [("https", "http"), ("socks", "socks5"), ("http", "http")];

    public static SystemProxy Parse(bool isEnabled, string? server, string? script)
    {
        if (!string.IsNullOrWhiteSpace(script))
        {
            return SystemProxy.Unsupported;
        }

        return isEnabled && !string.IsNullOrWhiteSpace(server) ? ParseServer(server.Trim()) : SystemProxy.Direct;
    }

    /// <summary>An address that cannot be understood is not the same as no proxy.</summary>
    private static SystemProxy ParseServer(string server) =>
        Uri.TryCreate(GetAddress(server), UriKind.Absolute, out var address)
            ? new SystemProxy(address, false)
            : SystemProxy.Unsupported;

    private static string? GetAddress(string server)
    {
        if (!server.Contains('='))
        {
            return AddScheme(server, "http");
        }

        var parts = server.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split('=', 2, StringSplitOptions.TrimEntries))
            .Where(part => part.Length == 2 && part[1].Length > 0)
            .DistinctBy(part => part[0].ToLowerInvariant())
            .ToDictionary(part => part[0].ToLowerInvariant(), part => part[1]);
        return Preference
            .Where(choice => parts.ContainsKey(choice.Key))
            .Select(choice => AddScheme(parts[choice.Key], choice.Scheme))
            .FirstOrDefault();
    }

    private static string AddScheme(string address, string scheme) =>
        address.Contains("://", StringComparison.Ordinal) ? address : $"{scheme}://{address}";
}
