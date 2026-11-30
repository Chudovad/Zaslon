using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Zaslon.Domain.Network;

/// <summary>A single address or a subnet.</summary>
public sealed record AddressRange
{
    private readonly IPNetwork _network;

    private AddressRange(IPNetwork network) => _network = network;

    /// <summary>Accepts "203.0.113.7", "203.0.113.0/24" and the IPv6 equivalents. Host bits are ignored.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out AddressRange? range)
    {
        range = null;
        var parts = (text ?? string.Empty).Trim().Split('/');
        if (parts.Length > 2 || !IPAddress.TryParse(parts[0], out var address))
        {
            return false;
        }

        var maximumPrefix = address.GetAddressBytes().Length * 8;
        var prefix = maximumPrefix;
        if (parts.Length == 2 && (!int.TryParse(parts[1], out prefix) || prefix < 0 || prefix > maximumPrefix))
        {
            return false;
        }

        range = new AddressRange(new IPNetwork(ClearHostBits(address, prefix), prefix));
        return true;
    }

    public static AddressRange Parse(string text) =>
        TryParse(text, out var range) ? range : throw new FormatException($"Not an address or a subnet: {text}");

    public bool Contains(IPAddress address) => _network.Contains(address);

    public override string ToString() =>
        _network.PrefixLength == _network.BaseAddress.GetAddressBytes().Length * 8
            ? _network.BaseAddress.ToString()
            : _network.ToString();

    private static IPAddress ClearHostBits(IPAddress address, int prefix)
    {
        var bytes = address.GetAddressBytes();
        for (var index = 0; index < bytes.Length; index++)
        {
            var networkBits = Math.Clamp(prefix - (index * 8), 0, 8);
            bytes[index] &= (byte)(0xFF << (8 - networkBits));
        }

        return new IPAddress(bytes);
    }
}
