using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Zaslon.Application.Abstractions;
using Zaslon.Application.Checks;
using Zaslon.Application.Freezing;
using Zaslon.Application.Protection;
using Zaslon.Contracts;
using Zaslon.Infrastructure.Network;
using Zaslon.Infrastructure.Storage;
using Zaslon.Infrastructure.Windows.Firewall;
using Zaslon.Infrastructure.Windows.Ipc;
using Zaslon.Infrastructure.Windows.Network;
using Zaslon.Infrastructure.Windows.Platform;
using Zaslon.Infrastructure.Windows.Processes;
using Zaslon.Infrastructure.Windows.Programs;

namespace Zaslon.Service;

internal static class ServiceHost
{
    public static async Task<int> RunAsync(ServiceOptions options)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddWindowsService(service => service.ServiceName = ZaslonPipe.ServiceName);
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
