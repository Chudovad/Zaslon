using System.ServiceProcess;
using Zaslon.Application.Freezing;
using Zaslon.Contracts;
using Zaslon.Domain.Settings;
using Zaslon.Infrastructure.Storage;
using Zaslon.Infrastructure.Windows.Firewall;
using Zaslon.Infrastructure.Windows.Platform;
using Zaslon.Infrastructure.Windows.Processes;

namespace Zaslon.Service;

/// <summary>
/// Removes all rules and resumes all programs, whether the service works or not.
/// Every step runs even if the previous ones have failed.
/// </summary>
internal sealed class UnblockCommand(ServiceOptions options)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private bool _hasFailed;

    public async Task<int> RunAsync()
    {
        await RunStepAsync("Выключение защиты в службе", TurnOffServiceAsync, isRequired: false);
        await RunStepAsync("Остановка службы", StopServiceAsync, isRequired: false);
        await RunStepAsync("Запрет включения до перезагрузки", RememberOffAsync);
        await RunStepAsync("Удаление правил фаервола", RemoveRulesAsync);
        await RunStepAsync("Разморозка программ", ResumeProgramsAsync);
        Console.WriteLine(_hasFailed ? "Сняты не все блокировки." : "Все блокировки сняты.");
        return _hasFailed ? 1 : 0;
    }

    private async Task RunStepAsync(string name, Func<CancellationToken, Task> step, bool isRequired = true)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            await step(timeout.Token);
            Console.WriteLine($"{name}: готово.");
        }
        catch (Exception exception)
        {
            _hasFailed |= isRequired;
            Console.WriteLine(isRequired ? $"{name}: ошибка. {exception.Message}" : $"{name}: пропущено.");
        }
    }

    private async Task TurnOffServiceAsync(CancellationToken cancellationToken)
    {
        await using var stream = await ZaslonPipe.ConnectAsync(options.PipeName, TimeSpan.FromSeconds(2), cancellationToken);
        await stream.WriteAsync<ClientMessage>(new TurnOffMessage(), cancellationToken);
        while (await stream.ReadAsync<ServerMessage>(cancellationToken) is { } message)
        {
            if (message is CompletedMessage completed)
            {
                ThrowIfFailed(completed);
                return;
            }
        }
    }

    private static void ThrowIfFailed(CompletedMessage completed)
    {
        if (completed.Error is { } error)
        {
            throw new InvalidOperationException(error);
        }
    }

    /// <summary>The service is named after its pipe, so a debug build does not stop the installed one.</summary>
    private Task StopServiceAsync(CancellationToken cancellationToken) => Task.Run(() =>
    {
        using var service = new ServiceController(options.PipeName);
        if (service.Status != ServiceControllerStatus.Stopped)
        {
            service.Stop();
            service.WaitForStatus(ServiceControllerStatus.Stopped, Timeout);
        }
    }, cancellationToken);

    private async Task RememberOffAsync(CancellationToken cancellationToken)
    {
        var store = new JsonRuntimeStateStore(options.RuntimePath);
        RuntimeState state = await store.LoadAsync(cancellationToken);
        await store.SaveAsync(state with { OffBootId = new WindowsBootIdentity().GetBootId() }, cancellationToken);
    }

    private static Task RemoveRulesAsync(CancellationToken cancellationToken)
    {
        new WindowsFirewall().RemoveAll();
        return Task.CompletedTask;
    }

    private Task ResumeProgramsAsync(CancellationToken cancellationToken)
    {
        var journal = new JsonFreezeJournal(options.FreezeJournalPath);
        return new ProcessFreezer(new WindowsProcessSuspender(), journal).ResumeRecordedAsync(cancellationToken);
    }
}
