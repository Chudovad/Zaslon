using System.Threading.Channels;
using Zaslon.Contracts;

namespace Zaslon.Service;

/// <summary>A connected window. Sending never waits, so a stuck window cannot delay protection.</summary>
internal sealed class ClientConnection(MessageStream stream)
{
    private const int MaximumQueueLength = 1000;

    private readonly Channel<ServerMessage> _outgoing = Channel.CreateBounded<ServerMessage>(MaximumQueueLength);

    /// <summary>A window that does not read is disconnected and has to connect again.</summary>
    public void Send(ServerMessage message)
    {
        if (!_outgoing.Writer.TryWrite(message))
        {
            _outgoing.Writer.TryComplete();
        }
    }

    public Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken) =>
        stream.ReadAsync<ClientMessage>(cancellationToken);

    public async Task RunSendingAsync(CancellationToken cancellationToken)
    {
        await foreach (var message in _outgoing.Reader.ReadAllAsync(cancellationToken))
        {
            await stream.WriteAsync(message, cancellationToken);
        }
    }
}
