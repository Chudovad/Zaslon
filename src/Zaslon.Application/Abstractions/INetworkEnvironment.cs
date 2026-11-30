using Zaslon.Domain.Network;

namespace Zaslon.Application.Abstractions;

public interface INetworkEnvironment
{
    /// <summary>Changes whenever routes, addresses or the system proxy change.</summary>
    string GetFingerprint();

    SystemProxy GetProxy();

    IReadOnlyList<NetworkAdapter> GetAdapters();
}
