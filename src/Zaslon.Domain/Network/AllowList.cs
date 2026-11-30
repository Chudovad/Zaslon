using System.Net;

namespace Zaslon.Domain.Network;

/// <summary>A connection is allowed when its address OR its country is listed.</summary>
public sealed record AllowList(IReadOnlyList<AddressRange> Ranges, IReadOnlyList<string> Countries)
{
    public static AllowList Empty { get; } = new([], []);

    public bool Allows(IPAddress address, string? country) =>
        Ranges.Any(range => range.Contains(address))
        || (country is not null && Countries.Contains(country, StringComparer.OrdinalIgnoreCase));
}
