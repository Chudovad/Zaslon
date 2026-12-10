using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Network;

/// <summary>
/// Finds the network services of the system settings behind interfaces. A VPN gets a new utun interface
/// on every connection, while its service keeps its identifier and name.
/// </summary>
internal static class NetworkServices
{
    private const string ServicePrefix = "Service/";

    private static readonly (string Pattern, string Field)[] Interfaces =
    [
        ("State:/Network/Service/[^/]+/IPv4", "InterfaceName"),
        ("State:/Network/Service/[^/]+/IPv6", "InterfaceName"),
        ("Setup:/Network/Service/[^/]+/Interface", "DeviceName"),
    ];

    /// <summary>Returns services by the BSD name of their interface.</summary>
    public static IReadOnlyDictionary<string, NetworkService> Read()
    {
        using var name = CFObject.String("Zaslon");
        using var store = CFObject.Own(SystemConfiguration.CreateStore(0, name.Handle, 0, 0));
        var services = new Dictionary<string, NetworkService>(StringComparer.Ordinal);
        if (store.IsNull)
        {
            return services;
        }

        foreach (var (pattern, field) in Interfaces)
        {
            foreach (var (serviceId, interfaceName) in ReadInterfaces(store, pattern, field))
            {
                services.TryAdd(interfaceName, new NetworkService(serviceId, ReadName(store, serviceId)));
            }
        }

        return services;
    }

    private static IEnumerable<(string ServiceId, string InterfaceName)> ReadInterfaces(CFObject store, string pattern, string field)
    {
        using var keyPattern = CFObject.String(pattern);
        using var keys = CFObject.Own(SystemConfiguration.CopyKeys(store.Handle, keyPattern.Handle));
        var found = new List<(string, string)>();
        foreach (var key in keys.Items())
        {
            using var value = CFObject.Own(SystemConfiguration.CopyValue(store.Handle, key));
            if (CFObject.ReadString(key) is { } text && GetServiceId(text) is { } serviceId
                && value.GetString(field) is { Length: > 0 } interfaceName)
            {
                found.Add((serviceId, interfaceName));
            }
        }

        return found;
    }

    private static string? ReadName(CFObject store, string serviceId)
    {
        using var key = CFObject.String($"Setup:/Network/Service/{serviceId}");
        using var value = CFObject.Own(SystemConfiguration.CopyValue(store.Handle, key.Handle));
        return value.GetString("UserDefinedName");
    }

    /// <summary>Takes "1234-ABCD" from "State:/Network/Service/1234-ABCD/IPv4".</summary>
    private static string? GetServiceId(string key)
    {
        var start = key.IndexOf(ServicePrefix, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += ServicePrefix.Length;
        var end = key.IndexOf('/', start);
        return end < 0 ? key[start..] : key[start..end];
    }
}
