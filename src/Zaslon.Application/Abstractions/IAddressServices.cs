using System.Net.Sockets;
using Zaslon.Domain.Network;

namespace Zaslon.Application.Abstractions;

public interface IAddressServices
{
    /// <summary>
    /// Asks every service in parallel over new connections. A failed service gives an answer without an address.
    /// </summary>
    /// <param name="family">Family of accepted addresses; Unspecified accepts any.</param>
    Task<IReadOnlyList<ServiceAnswer>> AskAsync(
        IReadOnlyList<string> urls, AddressFamily family, SystemProxy proxy, CancellationToken cancellationToken);
}
