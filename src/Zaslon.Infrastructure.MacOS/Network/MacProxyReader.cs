using Zaslon.Domain.Network;
using Zaslon.Infrastructure.MacOS.Native;
using Zaslon.Infrastructure.Network;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>Reads the proxy of the current network settings. On macOS it is the same for every user.</summary>
internal static class MacProxyReader
{
    private static readonly (string Prefix, string Key)[] Servers = [("HTTPS", "https"), ("SOCKS", "socks"), ("HTTP", "http")];

    public static SystemProxy Read()
    {
        using var proxies = CFObject.Own(SystemConfiguration.CopyProxies(0));
        if (proxies.IsNull)
        {
            return SystemProxy.Direct;
        }

        var servers = Servers.Select(server => ReadServer(proxies, server.Prefix, server.Key)).OfType<string>().ToList();
        return ProxyParser.Parse(servers.Count > 0, string.Join(';', servers), ReadScript(proxies));
    }

    /// <summary>Without a port the address keeps the default port of its scheme.</summary>
    private static string? ReadServer(CFObject proxies, string prefix, string key)
    {
        if (proxies.GetInt($"{prefix}Enable") != 1 || proxies.GetString($"{prefix}Proxy") is not { Length: > 0 } host)
        {
            return null;
        }

        return proxies.GetInt($"{prefix}Port") is { } port ? $"{key}={host}:{port}" : $"{key}={host}";
    }

    /// <summary>Automatic discovery has no script address, but cannot be followed either.</summary>
    private static string? ReadScript(CFObject proxies)
    {
        if (proxies.GetInt("ProxyAutoConfigEnable") == 1)
        {
            return proxies.GetString("ProxyAutoConfigURLString") ?? "pac";
        }

        return proxies.GetInt("ProxyAutoDiscoveryEnable") == 1 ? "wpad" : null;
    }
}
