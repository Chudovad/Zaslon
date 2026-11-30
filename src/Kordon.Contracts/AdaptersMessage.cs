using Kordon.Domain.Network;

namespace Kordon.Contracts;

public sealed record AdaptersMessage(IReadOnlyList<NetworkAdapter> Adapters) : ServerMessage;
