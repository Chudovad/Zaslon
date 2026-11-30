namespace Zaslon.Domain.Protection;

/// <summary>Ties a check to the network it was started on.</summary>
public readonly record struct CheckTicket(long Epoch);
