using System.IO.Pipes;
using System.Net.Sockets;

namespace Zaslon.Contracts;

/// <summary>
/// Where windows find the service: a named pipe on Windows, a Unix socket elsewhere.
/// <paramref name="Name"/> also names the service itself.
/// </summary>
public sealed record ServiceAddress(string Name, string SocketPath)
{
    public static ServiceAddress Installed { get; } = new("Zaslon", "/var/run/Zaslon.sock");

    /// <summary>A service run from a debug build does not interfere with the installed one.</summary>
    public static ServiceAddress Development { get; } =
        new("Zaslon.Dev", Path.Combine(Path.GetTempPath(), "Zaslon.Dev.sock"));

    public async Task<MessageStream> ConnectAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        new(OperatingSystem.IsWindows()
            ? await ConnectPipeAsync(timeout, cancellationToken)
            : await ConnectSocketAsync(timeout, cancellationToken));

    private async Task<Stream> ConnectPipeAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var pipe = new NamedPipeClientStream(".", Name, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await pipe.ConnectAsync(timeout, cancellationToken);
            return pipe;
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }

    /// <summary>A missing service is reported as <see cref="IOException"/>, the same as with a pipe.</summary>
    private async Task<Stream> ConnectSocketAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(timeout);
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(SocketPath), limit.Token);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch (SocketException exception)
        {
            socket.Dispose();
            throw new IOException(exception.Message, exception);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
