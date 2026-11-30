namespace Kordon.Domain.Network;

/// <param name="InstanceId">Changes when the adapter is recreated, even if <paramref name="Id"/> stays.</param>
public sealed record NetworkAdapter(Guid Id, string Name, string Description, bool IsUp, ulong InstanceId);
