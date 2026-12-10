using System.ComponentModel;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Ipc;

/// <summary>
/// Listens on a Unix socket that anyone may open; the kernel names the user of every connection,
/// and only root and the protected user are served.
/// </summary>
internal sealed class UnixSocketListener(string path, uint protectedUserId) : IClientListener, IDisposable
{
    private const uint RootUserId = 0;
    private const UnixFileMode AnyoneMayConnect =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite
        | UnixFileMode.OtherRead | UnixFileMode.OtherWrite;

    private readonly Lazy<Socket> _socket = new(() => Listen(path));

    public async Task<Stream> AcceptAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var client = await _socket.Value.AcceptAsync(cancellationToken);
            if (IsAllowed(client))
            {
                return new NetworkStream(client, ownsSocket: true);
            }

            client.Dispose();
        }
    }

    public void Dispose()
    {
        if (_socket.IsValueCreated)
        {
            _socket.Value.Dispose();
            File.Delete(path);
        }
    }

    /// <summary>A socket file left by a service that has crashed would make binding fail.</summary>
    private static Socket Listen(string path)
    {
        File.Delete(path);
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Bind(new UnixDomainSocketEndPoint(path));
            File.SetUnixFileMode(path, AnyoneMayConnect);
            socket.Listen();
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private bool IsAllowed(Socket client)
    {
        if (LibSystem.GetPeerId(client.Handle, out var userId, out _) != 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return userId is RootUserId || userId == protectedUserId;
    }
}
