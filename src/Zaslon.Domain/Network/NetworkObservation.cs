namespace Zaslon.Domain.Network;

/// <summary>Everything learned by one network check.</summary>
public sealed record NetworkObservation
{
    public AddressConsensus V4 { get; init; } = AddressConsensus.None;

    public AddressConsensus V6 { get; init; } = AddressConsensus.None;

    /// <summary>Answers of protected services. Empty when they were not asked.</summary>
    public IReadOnlyList<ServiceAnswer> Services { get; init; } = [];

    /// <summary>The user has selected VPN adapters and none of them is up.</summary>
    public bool IsAdapterMissing { get; init; }

    /// <summary>The system proxy is configured in a way that checks cannot follow.</summary>
    public bool IsProxyUnsupported { get; init; }
}
