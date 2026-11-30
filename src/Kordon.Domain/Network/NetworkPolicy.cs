namespace Kordon.Domain.Network;

/// <summary>Decides whether protected programs may use the network that was observed.</summary>
public sealed class NetworkPolicy(AllowList allowList, CheckMode mode, bool hasServices)
{
    public NetworkProblem Evaluate(NetworkObservation observation)
    {
        var problem = EvaluateConnection(observation);
        return problem == NetworkProblem.None ? EvaluateServices(observation.Services) : problem;
    }

    /// <summary>
    /// Everything except the services. They are asked only after this passes:
    /// a request sent outside the VPN would itself reveal the real address to them.
    /// </summary>
    public NetworkProblem EvaluateConnection(NetworkObservation observation) => observation switch
    {
        { IsAdapterMissing: true } => NetworkProblem.AdapterMissing,
        { IsProxyUnsupported: true } => NetworkProblem.ProxyUnsupported,
        _ when mode == CheckMode.ServicesOnly => NetworkProblem.None,
        _ => EvaluateAddresses(observation.V4, observation.V6),
    };

    private NetworkProblem EvaluateAddresses(AddressConsensus v4, AddressConsensus v6)
    {
        if (v4.Status == ConsensusStatus.NoAnswer && v6.Status == ConsensusStatus.NoAnswer)
        {
            return NetworkProblem.Offline;
        }

        var problem = EvaluateAddress(v4, NetworkProblem.AddressNotAllowed);
        return problem == NetworkProblem.None ? EvaluateAddress(v6, NetworkProblem.Ipv6NotAllowed) : problem;
    }

    private NetworkProblem EvaluateAddress(AddressConsensus consensus, NetworkProblem notAllowed) => consensus.Status switch
    {
        ConsensusStatus.NoAnswer => NetworkProblem.None,
        ConsensusStatus.Confirmed when allowList.Allows(consensus.Address!, consensus.Country) => NetworkProblem.None,
        ConsensusStatus.Confirmed => notAllowed,
        _ => NetworkProblem.AddressUnconfirmed,
    };

    private NetworkProblem EvaluateServices(IReadOnlyList<ServiceAnswer> services)
    {
        if (!hasServices && mode == CheckMode.Full)
        {
            return NetworkProblem.None;
        }

        var answered = services.Where(service => service.Address is not null).ToList();
        if (answered.Count == 0)
        {
            return NetworkProblem.ServicesSilent;
        }

        return answered.All(service => allowList.Allows(service.Address!, service.Country))
            ? NetworkProblem.None
            : NetworkProblem.ServiceAddressNotAllowed;
    }
}
