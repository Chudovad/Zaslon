using Zaslon.Domain.Network;

namespace Zaslon.Domain.Protection;

/// <summary>Everything the user sees about protection at a moment.</summary>
public sealed record ProtectionStatus
{
    public required ProtectionMode Mode { get; init; }

    public required ProtectionState State { get; init; }

    public required FreezeReason Reason { get; init; }

    public required NetworkProblem Problem { get; init; }

    public DateTimeOffset? PausedUntil { get; init; }

    public string? V4Address { get; init; }

    public string? V4Country { get; init; }

    public string? V6Address { get; init; }

    public string? V6Country { get; init; }

    /// <summary>Addresses seen by protected services, for display.</summary>
    public IReadOnlyList<string> Services { get; init; } = [];

    public int FrozenProcessCount { get; init; }

    /// <summary>Names of protected programs that are running.</summary>
    public IReadOnlyList<string> RunningPrograms { get; init; } = [];

    public string? FirewallError { get; init; }
}
