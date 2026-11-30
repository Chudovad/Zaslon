using System.Net;
using System.Net.Sockets;
using Kordon.Application.Abstractions;
using Kordon.Domain.Network;

namespace Kordon.Application.Tests.Fakes;

/// <summary>The network and the services reachable through it.</summary>
internal sealed class FakeNetwork : INetworkEnvironment, IAddressServices
{
    public const string AllowedAddress = "203.0.113.1";
    public const string ForbiddenAddress = "198.51.100.1";

    public string Fingerprint { get; set; } = "home";

    public string? Address { get; set; } = AllowedAddress;

    public string? AddressSeenByServices { get; set; } = AllowedAddress;

    public SystemProxy Proxy { get; set; } = SystemProxy.Direct;

    public List<NetworkAdapter> Adapters { get; } = [];

    public int ServiceRequests { get; private set; }

    /// <summary>When set, answers wait until it completes.</summary>
    public TaskCompletionSource? Delay { get; set; }

    public string GetFingerprint() => Fingerprint;

    public SystemProxy GetProxy() => Proxy;

    public IReadOnlyList<NetworkAdapter> GetAdapters() => [.. Adapters];

    public async Task<IReadOnlyList<ServiceAnswer>> AskAsync(
        IReadOnlyList<string> urls, AddressFamily family, SystemProxy proxy, CancellationToken cancellationToken)
    {
        var address = GetAnswer(family);
        if (Delay is { } delay)
        {
            await delay.Task.WaitAsync(cancellationToken);
        }

        return [.. urls.Select(url => new ServiceAnswer(url, address is null ? null : IPAddress.Parse(address), null))];
    }

    private string? GetAnswer(AddressFamily family)
    {
        switch (family)
        {
            case AddressFamily.InterNetwork:
                return Address;
            case AddressFamily.InterNetworkV6:
                return null;
            default:
                ServiceRequests++;
                return AddressSeenByServices;
        }
    }
}
