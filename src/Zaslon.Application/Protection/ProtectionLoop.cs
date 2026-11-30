using System.Threading.Channels;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Journal;

namespace Zaslon.Application.Protection;

/// <summary>Runs the engine on one logical thread: steps and commands never overlap.</summary>
public sealed class ProtectionLoop(ProtectionEngine engine, IEventJournal journal, TimeProvider timeProvider)
{
    private static readonly TimeSpan StepInterval = TimeSpan.FromMilliseconds(250);

    private readonly Channel<Func<CancellationToken, Task>> _commands =
        Channel.CreateUnbounded<Func<CancellationToken, Task>>(new UnboundedChannelOptions { SingleReader = true });

    private string? _lastError;

    /// <summary>Raised on the loop after every step and command.</summary>
    public event Action? Stepped;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await engine.StartAsync(cancellationToken);
        Stepped?.Invoke();
        while (!cancellationToken.IsCancellationRequested)
        {
            await WaitAsync(cancellationToken);
            await RunPendingAsync(cancellationToken);
            await RunSafelyAsync(engine.StepAsync, cancellationToken);
            Stepped?.Invoke();
        }
    }

    /// <summary>Runs an action on the loop and returns when it is done.</summary>
    public Task InvokeAsync(Func<ProtectionEngine, CancellationToken, Task> action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _commands.Writer.TryWrite(async cancellationToken =>
        {
            try
            {
                await action(engine, cancellationToken);
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        return completion.Task;
    }

    /// <summary>Makes the loop step at once, for example when the network changes.</summary>
    public void Wake() => _commands.Writer.TryWrite(_ => Task.CompletedTask);

    private async Task WaitAsync(CancellationToken cancellationToken)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var command = _commands.Reader.WaitToReadAsync(waiting.Token).AsTask();
        var delay = Task.Delay(StepInterval, timeProvider, waiting.Token);
        await Task.WhenAny(command, delay, engine.RunningCheck ?? delay);
        await waiting.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task RunPendingAsync(CancellationToken cancellationToken)
    {
        while (_commands.Reader.TryRead(out var command))
        {
            await command(cancellationToken);
        }
    }

    /// <summary>One failed step must not stop protection; the next one tries again.</summary>
    private async Task RunSafelyAsync(Func<CancellationToken, Task> step, CancellationToken cancellationToken)
    {
        try
        {
            await step(cancellationToken);
            _lastError = null;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (exception.Message != _lastError)
            {
                journal.Write(JournalLevel.Error, exception.Message);
            }

            _lastError = exception.Message;
        }
    }
}
