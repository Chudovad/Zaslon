using System.IO.Pipes;
using System.Net.Sockets;
using Zaslon.App.Services;
using Zaslon.Contracts;

namespace Zaslon.App.Tests;

public sealed class ServiceClientTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_connection_a_request_fails_at_once() =>
        Assert.NotNull(await new ServiceClient(CreateAddress()).SendAsync(new CheckNowMessage()));

    [Fact]
    public async Task Client_reconnects_and_fails_a_request_left_without_answer()
    {
        var address = CreateAddress();
        var client = new ServiceClient(address);
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var running = client.RunAsync(stopping.Token);

        Assert.NotNull(await ServeAsync(address, client, answers: false));
        Assert.Null(await ServeAsync(address, client, answers: true));

        await stopping.CancelAsync();
        await running;
        Assert.Null(client.Status);
    }

    private static ServiceAddress CreateAddress()
    {
        var name = $"Zaslon.Tests.{Guid.NewGuid():N}";
        return new ServiceAddress(name, Path.Combine(Path.GetTempPath(), $"{name}.sock"));
    }

    private static async Task<string?> ServeAsync(ServiceAddress address, ServiceClient client, bool answers)
    {
        Task<string?> request;
        await using (var connection = await AcceptAsync(address))
        {
            var stream = new MessageStream(connection);
            var connected = new TaskCompletionSource();
            client.StatusChanged += () => connected.TrySetResult();
            await stream.WriteAsync<ServerMessage>(new StatusMessage(Statuses.Safe), Token);
            await connected.Task.WaitAsync(Token);

            request = client.SendAsync(new CheckNowMessage());
            await stream.ReadAsync<ClientMessage>(Token);
            if (answers)
            {
                await stream.WriteAsync<ServerMessage>(new CompletedMessage(null), Token);
                await request;
            }
        }

        return await request;
    }

    /// <summary>Serves one connection over the transport of the platform.</summary>
    private static async Task<Stream> AcceptAsync(ServiceAddress address)
    {
        if (OperatingSystem.IsWindows())
        {
            var pipe = new NamedPipeServerStream(
                address.Name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            await pipe.WaitForConnectionAsync(Token);
            return pipe;
        }

        File.Delete(address.SocketPath);
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(address.SocketPath));
        listener.Listen();
        var socket = await listener.AcceptAsync(Token);
        File.Delete(address.SocketPath);
        return new NetworkStream(socket, ownsSocket: true);
    }
}
