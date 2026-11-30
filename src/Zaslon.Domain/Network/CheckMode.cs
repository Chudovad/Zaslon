namespace Zaslon.Domain.Network;

public enum CheckMode
{
    /// <summary>Both the external address and the address seen by protected services must be allowed.</summary>
    Full,

    /// <summary>Only the address seen by protected services counts: for a VPN that sends IP services directly.</summary>
    ServicesOnly,
}
