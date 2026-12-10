namespace Zaslon.Domain.Network;

/// <param name="Id">Stable key of the platform: a GUID on Windows, a network service or interface on macOS.</param>
/// <param name="InstanceId">Changes when the adapter is recreated, even if <paramref name="Id"/> stays.</param>
/// <param name="LeadsToInternet">Traffic to the internet goes through it now.</param>
public sealed record NetworkAdapter(
    string Id, string Name, string Description, bool IsUp, ulong InstanceId, bool LeadsToInternet = false);
