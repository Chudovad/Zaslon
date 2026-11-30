namespace Kordon.Domain.Network;

public enum NetworkProblem
{
    None,
    AdapterMissing,
    ProxyUnsupported,
    Offline,
    AddressUnconfirmed,
    AddressNotAllowed,
    Ipv6NotAllowed,
    ServiceAddressNotAllowed,
    ServicesSilent,
}
