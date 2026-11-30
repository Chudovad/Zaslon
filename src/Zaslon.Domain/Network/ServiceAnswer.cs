using System.Net;

namespace Zaslon.Domain.Network;

/// <summary>What one service says about our external address. No address means the service did not answer.</summary>
public sealed record ServiceAnswer(string Service, IPAddress? Address, string? Country);
