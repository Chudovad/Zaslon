using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.App.Tests;

internal static class Statuses
{
    public static ProtectionStatus Safe { get; } = Create(ProtectionMode.Active, ProtectionState.Safe);

    public static ProtectionStatus Checking { get; } =
        Create(ProtectionMode.Active, ProtectionState.Frozen) with { Reason = FreezeReason.Checking };

    public static ProtectionStatus Paused { get; } = Create(ProtectionMode.Paused, ProtectionState.Safe);

    public static ProtectionStatus NotConfigured { get; } = Create(ProtectionMode.NotConfigured, ProtectionState.Starting);

    public static ProtectionStatus Frozen(NetworkProblem problem) =>
        Create(ProtectionMode.Active, ProtectionState.Frozen) with { Reason = FreezeReason.NetworkProblem, Problem = problem };

    private static ProtectionStatus Create(ProtectionMode mode, ProtectionState state) => new()
    {
        Mode = mode,
        State = state,
        Reason = FreezeReason.None,
        Problem = NetworkProblem.None,
    };
}
