using System.Net.Sockets;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Network;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Checks;

/// <summary>Finds out which external address this computer has and what protected services see.</summary>
public sealed class NetworkChecker(IAddressServices services, INetworkEnvironment environment)
{
    public async Task<NetworkObservation> CheckAsync(
        ZaslonSettings settings, bool askProtectedServices, CancellationToken cancellationToken)
    {
        var proxy = environment.GetProxy();
        var v4 = AskAsync(settings.V4Services, AddressFamily.InterNetwork, proxy, cancellationToken);
        var v6 = AskAsync(settings.V6Services, AddressFamily.InterNetworkV6, proxy, cancellationToken);

        var observation = new NetworkObservation
        {
            V4 = await v4,
            V6 = await v6,
            IsAdapterMissing = IsAdapterMissing(settings),
            IsProxyUnsupported = proxy.IsUnsupported,
        };

        var mayAsk = askProtectedServices
            && settings.GetNetworkPolicy().EvaluateConnection(observation) == NetworkProblem.None;
        return mayAsk
            ? observation with { Services = await AskProtectedServicesAsync(settings, proxy, cancellationToken) }
            : observation;
    }

    private async Task<AddressConsensus> AskAsync(
        IReadOnlyList<string> urls, AddressFamily family, SystemProxy proxy, CancellationToken cancellationToken) =>
        proxy.IsUnsupported
            ? AddressConsensus.None
            : AddressConsensus.From(await services.AskAsync(urls, family, proxy, cancellationToken));

    private Task<IReadOnlyList<ServiceAnswer>> AskProtectedServicesAsync(
        ZaslonSettings settings, SystemProxy proxy, CancellationToken cancellationToken)
    {
        string[] urls = [.. settings.ProtectedHosts.Select(host => $"https://{host}/cdn-cgi/trace")];
        return services.AskAsync(urls, AddressFamily.Unspecified, proxy, cancellationToken);
    }

    private bool IsAdapterMissing(ZaslonSettings settings) =>
        settings.Adapters.Count > 0
        && !AdapterSelection.FindPresent(settings.Adapters, environment.GetAdapters()).Any(adapter => adapter.IsUp);
}
