using Zaslon.Domain.Protection;

namespace Zaslon.Contracts;

public sealed record StatusMessage(ProtectionStatus Status) : ServerMessage;
