using System.Net;
using System.Net.Sockets;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Network;

namespace Zaslon.Infrastructure.Network;

/// <summary>
/// Every check uses its own connections: a reused one stays on the old route and reports the old address.
/// </summary>
public sealed class HttpAddressServices : IAddressServices
{
    private const int MaximumAnswerSize = 16 * 1024;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);

    public async Task<IReadOnlyList<ServiceAnswer>> AskAsync(
        IReadOnlyList<string> urls, AddressFamily family, SystemProxy proxy, CancellationToken cancellationToken)
    {
        using var client = CreateClient(family, proxy);
        return await Task.WhenAll(urls.Select(url => AskAsync(client, url, family, cancellationToken)));
    }

    private static async Task<ServiceAnswer> AskAsync(
        HttpClient client, string url, AddressFamily family, CancellationToken cancellationToken)
    {
        try
        {
            var body = await client.GetStringAsync(url, cancellationToken);
            return ServiceAnswerParser.Parse(url, body, family);
        }
        catch (Exception exception) when (IsExpected(exception) && !cancellationToken.IsCancellationRequested)
        {
            return ServiceAnswerParser.Failed(url);
        }
    }

    private static bool IsExpected(Exception exception) =>
        exception is HttpRequestException or OperationCanceledException or IOException or InvalidOperationException;

    private static HttpClient CreateClient(AddressFamily family, SystemProxy proxy)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            PooledConnectionLifetime = TimeSpan.Zero,
            UseCookies = false,
            UseProxy = proxy.Address is not null,
            Proxy = proxy.Address is null ? null : new WebProxy(proxy.Address),
        };

        // A proxy chooses the family itself; its answers are still filtered by family.
        if (proxy.Address is null)
        {
            handler.ConnectCallback = (context, token) => ConnectAsync(context.DnsEndPoint, family, token);
        }

        var client = new HttpClient(handler) { Timeout = Timeout, MaxResponseContentBufferSize = MaximumAnswerSize };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("curl/8.7.1");
        client.DefaultRequestHeaders.ConnectionClose = true;
        return client;
    }

    private static async ValueTask<Stream> ConnectAsync(
        DnsEndPoint endpoint, AddressFamily family, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, family, cancellationToken);
        var socket = family == AddressFamily.Unspecified
            ? new Socket(SocketType.Stream, ProtocolType.Tcp)
            : new Socket(family, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
