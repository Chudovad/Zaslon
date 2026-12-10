using Microsoft.Extensions.Hosting;
using Zaslon.Application.Abstractions;
using Zaslon.Application.Protection;
using Zaslon.Domain.Journal;

namespace Zaslon.Service;

/// <summary>
/// Runs the protection loop and feeds it with system events. Stopping the service leaves programs frozen
/// and rules in place: only the user's "Exit" lifts them.
/// </summary>
internal sealed class ProtectionWorker(
    ProtectionLoop loop,
    ISystemEvents systemEvents,
    IEventJournal journal) : BackgroundService
{
    /// <summary>Windows waits about this long before going to sleep anyway.</summary>
    private static readonly TimeSpan SuspendTimeout = TimeSpan.FromSeconds(1.5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        systemEvents.NetworkChanged += loop.Wake;
        systemEvents.Suspending += OnSuspending;
        systemEvents.Resumed += OnResumed;
        systemEvents.InstalledProgramsChanged += OnInstallFolderChanged;
        try
        {
            await loop.RunAsync(stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            // Ending the process without a regular stop makes Windows or launchd restart the service.
            journal.Write(JournalLevel.Error, $"Служба остановлена из-за ошибки: {exception.Message}");
            Environment.Exit(1);
        }
    }

    private void OnSuspending() =>
        loop.InvokeAsync((engine, token) => engine.SuspendAsync(token)).Wait(SuspendTimeout);

    private void OnResumed() => _ = loop.InvokeAsync((engine, token) => engine.ResumeAsync(token));

    private void OnInstallFolderChanged() => _ = loop.InvokeAsync((engine, _) =>
    {
        engine.OnInstalledProgramsChanged();
        return Task.CompletedTask;
    });
}
