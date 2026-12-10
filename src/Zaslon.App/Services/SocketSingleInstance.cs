using System.Net.Sockets;

namespace Zaslon.App.Services;

/// <summary>
/// A lock file decides which copy runs: the system releases it when the process ends, even after a crash,
/// so a socket left behind is never taken for a running copy. The socket only carries requests to show the window:
/// if it cannot be opened, the app runs without them.
/// </summary>
internal sealed class SocketSingleInstance : ISingleInstance
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);

    private readonly FileStream _lock;
    private readonly Socket? _socket;
    private readonly string _socketPath;

    private SocketSingleInstance(FileStream lockFile, Socket? socket, string socketPath) =>
        (_lock, _socket, _socketPath) = (lockFile, socket, socketPath);

    /// <summary>Returns null when another copy is running.</summary>
    public static SocketSingleInstance? TryAcquire(string name)
    {
        FileStream lockFile;
        try
        {
            lockFile = new FileStream(GetPath(name, "lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }

        var socketPath = GetPath(name, "sock");
        return new SocketSingleInstance(lockFile, TryListen(socketPath), socketPath);
    }

    public static void ShowRunning(string name)
    {
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        using var timeout = new CancellationTokenSource(ConnectTimeout);
        try
        {
            socket.ConnectAsync(new UnixDomainSocketEndPoint(GetPath(name, "sock")), timeout.Token).AsTask().Wait();
        }
        catch (AggregateException)
        {
            // The other copy is closing or busy; there is nothing to show.
        }
    }

    public async Task ListenAsync(Action show, CancellationToken cancellationToken)
    {
        while (_socket is not null && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var client = await _socket.AcceptAsync(cancellationToken);
                show();
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                return;
            }
        }
    }

    public void Dispose()
    {
        if (_socket is not null)
        {
            _socket.Dispose();
            File.Delete(_socketPath);
        }

        _lock.Dispose();
    }

    private static Socket? TryListen(string path)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            File.Delete(path);
            socket.Bind(new UnixDomainSocketEndPoint(path));
            socket.Listen();
            return socket;
        }
        catch (Exception exception) when (exception is SocketException or IOException or UnauthorizedAccessException)
        {
            socket.Dispose();
            return null;
        }
    }

    /// <summary>The temporary folder of macOS belongs to the user, so each user has a copy of its own.</summary>
    private static string GetPath(string name, string extension) =>
        Path.Combine(Path.GetTempPath(), $"{name}.App.{extension}");
}
