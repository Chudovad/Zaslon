using System.IO.Pipes;
using System.Text.Json;
using Kordon.Application.Protection;
using Kordon.Contracts;
using Kordon.Infrastructure.Windows.Ipc;
using Microsoft.Extensions.Hosting;

namespace Kordon.Service;

/// <summary>Accepts connections of windows. Trouble with one of them does not affect protection.</summary>
internal sealed class PipeWorker(
    SecurePipeFactory pipes, ProtectionLoop loop, StatePublisher publisher, ClientMessageHandler handler) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var pipe = pipes.Create();
                await pipe.WaitForConnectionAsync(stoppingToken);
                _ = ServeAsync(pipe, stoppingToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task ServeAsync(NamedPipeServerStream pipe, CancellationToken stoppingToken)
    {
        await using var stream = new MessageStream(pipe);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var client = new ClientConnection(stream);
        try
        {
            await loop.InvokeAsync((_, _) =>
            {
                publisher.Add(client);
                return Task.CompletedTask;
            });
            await Task.WhenAny(client.RunSendingAsync(ending.Token), ReceiveAsync(client, ending.Token));
        }
        finally
        {
            publisher.Remove(client);
            await ending.CancelAsync();
        }
    }

    private async Task ReceiveAsync(ClientConnection client, CancellationToken cancellationToken)
    {
        try
        {
            while (await client.ReceiveAsync(cancellationToken) is { } message)
            {
                client.Send(await handler.HandleAsync(message));
            }
        }
        catch (Exception exception) when (exception is IOException or JsonException or InvalidDataException or OperationCanceledException)
        {
            // The window has gone or speaks nonsense; the connection is closed.
        }
    }
}
