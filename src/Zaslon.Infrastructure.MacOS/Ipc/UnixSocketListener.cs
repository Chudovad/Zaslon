using System.Net.Sockets;
using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Ipc;

/// <summary>
/// Listens on a Unix socket that anyone may open; the kernel names the user of every connection,
/// and only root and the protected user are served. Failures are reported as <see cref="IOException"/>,
/// the same as with a pipe, so the caller retries instead of stopping.
/// </summary>
internal sealed class UnixSocketListener(string path, uint protectedUserId) : IClientListener, IDisposable
{
    private const uint RootUserId = 0;
    private const UnixFileMode AnyoneMayConnect =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite;

    /// <summary>Created on first use; a failed attempt is tried again on the next call.</summary>
    private Socket? _socket;

    public async Task<Stream> AcceptAsync(CancellationToken cancellationToken)
    {
        var socket = _socket ??= Listen(path);
        while (true)
        {
            var client = await AcceptClientAsync(socket, cancellationToken);
            if (IsAllowed(client))
            {
                return new NetworkStream(client, ownsSocket: true);
            }

            client.Dispose();
        }
    }

    public void Dispose()
    {
        if (_socket is not null)
        {
            _socket.Dispose();
            File.Delete(path);
        }
    }

    /// <summary>A socket file left by a service that has crashed would make binding fail.</summary>
    private static Socket Listen(string path)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            File.Delete(path);
            socket.Bind(new UnixDomainSocketEndPoint(path));
            File.SetUnixFileMode(path, AnyoneMayConnect);
            socket.Listen();
            return socket;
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

    private static async Task<Socket> AcceptClientAsync(Socket socket, CancellationToken cancellationToken)
    {
        try
        {
            return await socket.AcceptAsync(cancellationToken);
        }
        catch (SocketException exception)
        {
            throw new IOException(exception.Message, exception);
        }
    }

    /// <summary>A client that has already gone has no user, and is not served.</summary>
    private bool IsAllowed(Socket client) =>
        LibSystem.GetPeerId(client.Handle, out var userId, out _) == 0
        && (userId is RootUserId || userId == protectedUserId);
}
