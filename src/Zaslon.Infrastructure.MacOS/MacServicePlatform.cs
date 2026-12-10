using System.Globalization;
using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.MacOS.Firewall;
using Zaslon.Infrastructure.MacOS.Ipc;
using Zaslon.Infrastructure.MacOS.Native;
using Zaslon.Infrastructure.MacOS.Network;
using Zaslon.Infrastructure.MacOS.Platform;
using Zaslon.Infrastructure.MacOS.Processes;
using Zaslon.Infrastructure.MacOS.Programs;

namespace Zaslon.Infrastructure.MacOS;

/// <param name="userId">The installer passes the uid of the user: the daemon runs as root.</param>
/// <param name="serviceName">Names the launchd job of the service.</param>
/// <param name="socketPath">Where windows connect to the service.</param>
public sealed class MacServicePlatform(string? userId, string serviceName, string socketPath) : IServicePlatform
{
    private readonly uint _userId = userId is null
        ? LibSystem.GetUserId()
        : uint.Parse(userId, CultureInfo.InvariantCulture);

    public IProcessCatalog CreateProcessCatalog() => new MacProcessCatalog();

    public IProcessSuspender CreateProcessSuspender() => new MacProcessSuspender();

    public IFirewall CreateFirewall() => new NoFirewall();

    public IExecutableFinder CreateExecutableFinder() => new MacExecutableFinder();

    public INetworkEnvironment CreateNetworkEnvironment(TimeProvider timeProvider) => new MacNetworkEnvironment(timeProvider);

    public IBootIdentity CreateBootIdentity() => new MacBootIdentity();

    public ISystemEvents CreateSystemEvents() => new MacSystemEvents();

    public IClientListener CreateClientListener() => new UnixSocketListener(socketPath, _userId);

    public IServiceControl CreateServiceControl() => new LaunchdServiceControl(LaunchdLabels.Daemon(serviceName));

    public IAutostartCleaner CreateAutostartCleaner() => new MacAutostartCleaner();
}
