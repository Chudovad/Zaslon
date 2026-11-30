using Kordon.Domain.Protection;

namespace Kordon.Contracts;

public sealed record StatusMessage(ProtectionStatus Status) : ServerMessage;
