namespace Kordon.Domain.Protection;

public enum FreezeReason
{
    None,

    /// <summary>The network has changed and has not been checked yet.</summary>
    Checking,
    Sleeping,

    /// <summary>The last check found a problem.</summary>
    NetworkProblem,
}
