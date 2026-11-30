using Zaslon.Domain.Network;

namespace Zaslon.Contracts;

public sealed record AdaptersMessage(IReadOnlyList<NetworkAdapter> Adapters) : ServerMessage;
