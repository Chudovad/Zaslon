using Kordon.Application.Abstractions;
using Kordon.Application.Checks;
using Kordon.Application.Freezing;
using Kordon.Application.Protection;
using Kordon.Contracts;
using Kordon.Infrastructure.Network;
using Kordon.Infrastructure.Storage;
using Kordon.Infrastructure.Windows.Firewall;
using Kordon.Infrastructure.Windows.Ipc;
using Kordon.Infrastructure.Windows.Network;
using Kordon.Infrastructure.Windows.Platform;
using Kordon.Infrastructure.Windows.Processes;
using Kordon.Infrastructure.Windows.Programs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kordon.Service;

internal static class ServiceHost
{
    public static async Task<int> RunAsync(ServiceOptions options)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddWindowsService(service => service.ServiceName = KordonPipe.ServiceName);
        AddPlatform(builder.Services, options);
        AddStorage(builder.Services, options);
        AddProtection(builder.Services);

        using var host = builder.Build();
        await host.RunAsync();
        return Environment.ExitCode;
    }

    private static void AddPlatform(IServiceCollection services, ServiceOptions options)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(options.User);
        services.AddSingleton(new SecurePipeFactory(options.PipeName, options.User));
        services.AddSingleton<IBootIdentity, WindowsBootIdentity>();
        services.AddSingleton<INetworkEnvironment, WindowsNetworkEnvironment>();
        services.AddSingleton<IAddressServices, HttpAddressServices>();
        services.AddSingleton<IProcessSuspender, WindowsProcessSuspender>();
        services.AddSingleton<NetworkEvents>();
        services.AddSingleton<PowerEvents>();
        services.AddSingleton<InstallFolderWatcher>();
#if DEBUG
        services.AddSingleton<IProcessCatalog>(new Development.TestAppCatalog(new WindowsProcessCatalog()));
        services.AddSingleton<IFirewall>(new Development.TestAppFirewall(new WindowsFirewall()));
        services.AddSingleton<IExecutableFinder>(new Development.TestAppFinder());
#else
        services.AddSingleton<IProcessCatalog, WindowsProcessCatalog>();
        services.AddSingleton<IFirewall, WindowsFirewall>();
        services.AddSingleton<IExecutableFinder, WindowsExecutableFinder>();
#endif
    }

    private static void AddStorage(IServiceCollection services, ServiceOptions options)
    {
        services.AddSingleton<ISettingsStore>(new JsonSettingsStore(options.SettingsPath));
        services.AddSingleton<IRuntimeStateStore>(new JsonRuntimeStateStore(options.RuntimePath));
        services.AddSingleton<IFreezeJournal>(new JsonFreezeJournal(options.FreezeJournalPath));
        services.AddSingleton<IEventJournal>(new FileEventJournal(options.EventJournalPath, TimeProvider.System));
    }

    private static void AddProtection(IServiceCollection services)
    {
        services.AddSingleton<ProcessFreezer>();
        services.AddSingleton<FirewallSynchronizer>();
        services.AddSingleton<ProgramGuard>();
        services.AddSingleton<NetworkChecker>();
        services.AddSingleton<CheckScheduler>();
        services.AddSingleton<ProtectionEngine>();
        services.AddSingleton<ProtectionLoop>();
        services.AddSingleton<StatePublisher>();
        services.AddSingleton<ClientMessageHandler>();
        services.AddHostedService<ProtectionWorker>();
        services.AddHostedService<PipeWorker>();
    }
}
