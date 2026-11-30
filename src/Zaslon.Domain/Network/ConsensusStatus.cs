namespace Zaslon.Domain.Network;

public enum ConsensusStatus
{
    /// <summary>No service answered: there is no connectivity over this address family.</summary>
    NoAnswer,

    /// <summary>Too few services answered.</summary>
    Unconfirmed,

    /// <summary>Services see different addresses.</summary>
    Conflict,

    Confirmed,
}
