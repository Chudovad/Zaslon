namespace Zaslon.Infrastructure.MacOS.Network;

/// <param name="Name">The name shown in the system settings; null when the service has none.</param>
internal sealed record NetworkService(string Id, string? Name);
