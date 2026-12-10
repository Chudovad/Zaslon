using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Zaslon.Application.Abstractions;
using Zaslon.Application.Checks;
using Zaslon.Application.Freezing;
using Zaslon.Application.Protection;
using Zaslon.Infrastructure.Network;
using Zaslon.Infrastructure.Storage;

namespace Zaslon.Service;

internal static class ServiceHost
{
    public static async Task<int> RunAsync(ServiceOptions options)
    {
        var builder = Host.CreateApplicationBuilder();
#if WINDOWS
        builder.Services.AddWindowsService(service => service.ServiceName = options.Address.Name);
#endif
        AddPlatform(builder.Services, ServicePlatform.Create(options));
        AddStorage(builder.Services, options);
        AddProtection(builder.Services);

        using var host = builder.Build();
        await host.RunAsync();
        return Environment.ExitCode;
    }

    /// <summary>Registered by factories, so that the container disposes what it has created.</summary>
    private static void AddPlatform(IServiceCollection services, IServicePlatform platform)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_ => platform.CreateClientListener());
        services.AddSingleton(_ => platform.CreateBootIdentity());
        services.AddSingleton(provider => platform.CreateNetworkEnvironment(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IAddressServices, HttpAddressServices>();
        services.AddSingleton(_ => platform.CreateProcessSuspender());
        services.AddSingleton(_ => platform.CreateSystemEvents());
#if DEBUG
        services.AddSingleton<IProcessCatalog>(_ => new Development.TestAppCatalog(platform.CreateProcessCatalog()));
        services.AddSingleton<IFirewall>(_ => new Development.TestAppFirewall(platform.CreateFirewall()));
        services.AddSingleton<IExecutableFinder>(_ => new Development.TestAppFinder());
#else
        services.AddSingleton(_ => platform.CreateProcessCatalog());
        services.AddSingleton(_ => platform.CreateFirewall());
        services.AddSingleton(_ => platform.CreateExecutableFinder());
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
