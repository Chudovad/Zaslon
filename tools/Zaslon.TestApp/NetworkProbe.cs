using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Zaslon.TestApp;

/// <summary>Tries every kind of connection the firewall has to allow or block.</summary>
internal sealed class NetworkProbe : IDisposable
{
    private static readonly IPEndPoint PublicHttp = new(IPAddress.Parse("1.1.1.1"), 80);
    private static readonly IPEndPoint PublicDns = new(IPAddress.Parse("1.1.1.1"), 53);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
    private static readonly byte[] HttpRequest = Encoding.ASCII.GetBytes(
        "GET /cdn-cgi/trace HTTP/1.1\r\nHost: 1.1.1.1\r\nUser-Agent: zaslon-test\r\n\r\n");

    // A minimal DNS question: id 0x4B4F, recursion desired, "example.com" A IN.
    private static readonly byte[] DnsQuestion =
    [
        0x4B, 0x4F, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0,
        7, .. "example"u8, 3, .. "com"u8, 0, 0, 1, 0, 1,
    ];

    private readonly TestAppOptions _options;
    private readonly TcpListener _loopback = new(IPAddress.Loopback, 0);
    private Socket? _persistent;

    public NetworkProbe(TestAppOptions options)
    {
        _options = options;
        _loopback.Start();
    }

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var results = new List<Task<string>>
        {
            ReportAsync("tcp", RequestOverNewConnectionAsync, cancellationToken),
            ReportAsync("tcp-persistent", RequestOverPersistentConnectionAsync, cancellationToken),
            ReportAsync("udp", AskDnsAsync, cancellationToken),
            ReportAsync("loopback", ConnectToLoopbackAsync, cancellationToken),
        };

        if (_options.Lan is { } lan)
        {
            results.Add(ReportAsync("lan", token => ConnectAsync(lan, token), cancellationToken));
        }

        return string.Join(' ', await Task.WhenAll(results));
    }

    public void Dispose()
    {
        _persistent?.Dispose();
        _loopback.Dispose();
    }

    private static async Task<string> ReportAsync(
        string name, Func<CancellationToken, Task> probe, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            await probe(timeout.Token);
            return $"{name}=OK";
        }
        catch (SocketException exception)
        {
            return $"{name}={exception.SocketErrorCode}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return $"{name}=Timeout";
        }
    }

    private async Task RequestOverNewConnectionAsync(CancellationToken cancellationToken)
    {
        using var socket = CreateSocket(SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(PublicHttp, cancellationToken);
        await RequestAsync(socket, cancellationToken);
    }

    /// <summary>Keeps one connection open to see whether a new filter cuts existing connections.</summary>
    private async Task RequestOverPersistentConnectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_persistent is null)
            {
                _persistent = CreateSocket(SocketType.Stream, ProtocolType.Tcp);
                await _persistent.ConnectAsync(PublicHttp, cancellationToken);
            }

            await RequestAsync(_persistent, cancellationToken);
        }
        catch
        {
            _persistent?.Dispose();
            _persistent = null;
            throw;
        }
    }

    private static async Task RequestAsync(Socket socket, CancellationToken cancellationToken)
    {
        await socket.SendAsync(HttpRequest, cancellationToken);
        var buffer = new byte[4096];
        if (await socket.ReceiveAsync(buffer, cancellationToken) == 0)
        {
            throw new SocketException((int)SocketError.ConnectionReset);
        }
    }

    private async Task AskDnsAsync(CancellationToken cancellationToken)
    {
        using var socket = CreateSocket(SocketType.Dgram, ProtocolType.Udp);
        await socket.ConnectAsync(PublicDns, cancellationToken);
        await socket.SendAsync(DnsQuestion, cancellationToken);
        await socket.ReceiveAsync(new byte[512], cancellationToken);
    }

    private async Task ConnectToLoopbackAsync(CancellationToken cancellationToken)
    {
        var accepting = _loopback.AcceptSocketAsync(cancellationToken).AsTask();
        using var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        await client.ConnectAsync(_loopback.LocalEndpoint, cancellationToken);
        using var accepted = await accepting;
    }

    private static async Task ConnectAsync(IPEndPoint endpoint, CancellationToken cancellationToken)
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(endpoint, cancellationToken);
    }

    private Socket CreateSocket(SocketType type, ProtocolType protocol)
    {
        var socket = new Socket(AddressFamily.InterNetwork, type, protocol);
        if (_options.BindTo is { } address)
        {
            socket.Bind(new IPEndPoint(address, 0));
        }

        return socket;
    }
}
