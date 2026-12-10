using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Zaslon.Application.Abstractions;
using Zaslon.Application.Protection;
using Zaslon.Contracts;

namespace Zaslon.Service;

/// <summary>Accepts connections of windows. Trouble with one of them does not affect protection.</summary>
internal sealed class PipeWorker(
    IClientListener listener, ProtectionLoop loop, StatePublisher publisher, ClientMessageHandler handler) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connection = await listener.AcceptAsync(stoppingToken);
                _ = ServeAsync(connection, stoppingToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task ServeAsync(Stream connection, CancellationToken stoppingToken)
    {
        await using var stream = new MessageStream(connection);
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
