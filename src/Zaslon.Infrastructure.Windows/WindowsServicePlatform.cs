using System.Security.Principal;
using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.Windows.Firewall;
using Zaslon.Infrastructure.Windows.Ipc;
using Zaslon.Infrastructure.Windows.Network;
using Zaslon.Infrastructure.Windows.Platform;
using Zaslon.Infrastructure.Windows.Processes;
using Zaslon.Infrastructure.Windows.Programs;

namespace Zaslon.Infrastructure.Windows;

/// <param name="userSid">The installer passes the SID of the user: the service runs under another account.</param>
/// <param name="serviceName">Names both the service and its pipe.</param>
public sealed class WindowsServicePlatform(string? userSid, string serviceName) : IServicePlatform
{
    private readonly ProtectedUser _user = userSid is null
        ? ProtectedUser.Current()
        : new ProtectedUser(new SecurityIdentifier(userSid));

    public IProcessCatalog CreateProcessCatalog() => new WindowsProcessCatalog();

    public IProcessSuspender CreateProcessSuspender() => new WindowsProcessSuspender();

    public IFirewall CreateFirewall() => new WindowsFirewall();

    public IExecutableFinder CreateExecutableFinder() => new WindowsExecutableFinder(_user);

    public INetworkEnvironment CreateNetworkEnvironment(TimeProvider timeProvider) =>
        new WindowsNetworkEnvironment(_user, timeProvider);

    public IBootIdentity CreateBootIdentity() => new WindowsBootIdentity();

    public ISystemEvents CreateSystemEvents() => new WindowsSystemEvents(_user);

    public IClientListener CreateClientListener() => new PipeListener(new SecurePipeFactory(serviceName, _user));

    public IServiceControl CreateServiceControl() => new WindowsServiceControl(serviceName);

    public IAutostartCleaner CreateAutostartCleaner() => new WindowsAutostartCleaner();
}
