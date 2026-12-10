namespace Zaslon.Domain.Firewall;

/// <summary>
/// Programs that may reach the network only through the given adapters, loopback and the local network.
/// An adapter that is absent right now gives no access.
/// </summary>
public sealed record FirewallPolicy(IReadOnlyCollection<string> ExecutablePaths, IReadOnlyCollection<string> AdapterIds);
