namespace Zaslon.Domain.Settings;

/// <summary>Found by id; by name together with description when the VPN client has recreated the adapter.</summary>
public sealed record SelectedAdapter(string Id, string Name, string Description);
