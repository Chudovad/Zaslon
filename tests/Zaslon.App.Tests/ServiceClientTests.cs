using System.IO.Pipes;
using Zaslon.App.Services;
using Zaslon.Contracts;

namespace Zaslon.App.Tests;

public sealed class ServiceClientTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_connection_a_request_fails_at_once() =>
        Assert.NotNull(await new ServiceClient("Zaslon.Tests.None").SendAsync(new CheckNowMessage()));

    [Fact]
    public async Task Client_reconnects_and_fails_a_request_left_without_answer()
    {
        var name = $"Zaslon.Tests.{Guid.NewGuid():N}";
        var client = new ServiceClient(name);
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var running = client.RunAsync(stopping.Token);

        Assert.NotNull(await ServeAsync(name, client, answers: false));
        Assert.Null(await ServeAsync(name, client, answers: true));

        await stopping.CancelAsync();
        await running;
        Assert.Null(client.Status);
    }

    private static async Task<string?> ServeAsync(string name, ServiceClient client, bool answers)
    {
        Task<string?> request;
        await using (var pipe = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
        {
            await pipe.WaitForConnectionAsync(Token);
            var stream = new MessageStream(pipe);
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
}
