namespace Zaslon.Application.Abstractions;

/// <summary>Creates everything the service needs from the operating system it runs on.</summary>
public interface IServicePlatform
{
    IProcessCatalog CreateProcessCatalog();

    IProcessSuspender CreateProcessSuspender();

    IFirewall CreateFirewall();

    IExecutableFinder CreateExecutableFinder();

    INetworkEnvironment CreateNetworkEnvironment(TimeProvider timeProvider);

    IBootIdentity CreateBootIdentity();

    ISystemEvents CreateSystemEvents();

    IClientListener CreateClientListener();

    IServiceControl CreateServiceControl();

    IAutostartCleaner CreateAutostartCleaner();
}
