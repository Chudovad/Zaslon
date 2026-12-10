using System.Net.Sockets;
using Zaslon.Infrastructure.MacOS.Ipc;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Tests;

public sealed class UnixSocketListenerTests
{
    [Fact]
    public async Task Protected_user_is_served()
    {
        MacOS.Require();
        var path = Path.Combine(Path.GetTempPath(), $"zaslon-test-{Guid.NewGuid():N}.sock");
        using var listener = new UnixSocketListener(path, LibSystem.GetUserId());
        var cancellation = TestContext.Current.CancellationToken;

        var accepting = listener.AcceptAsync(cancellation);
        using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint(path), cancellation);
        await using var server = await accepting;
        await client.SendAsync(new byte[] { 42 }, cancellation);
        var received = new byte[1];
        await server.ReadExactlyAsync(received, cancellation);

        Assert.Equal(42, received[0]);
    }

    [Fact]
    public async Task Other_users_are_turned_away()
    {
        MacOS.Require();
        Assert.SkipWhen(LibSystem.GetUserId() == 0, "Root обслуживается всегда.");
        var path = Path.Combine(Path.GetTempPath(), $"zaslon-test-{Guid.NewGuid():N}.sock");
        using var listener = new UnixSocketListener(path, LibSystem.GetUserId() + 1);
        var cancellation = TestContext.Current.CancellationToken;

        var accepting = listener.AcceptAsync(cancellation);
        using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint(path), cancellation);
        var received = await client.ReceiveAsync(new byte[1], cancellation);

        Assert.Equal(0, received);
        Assert.False(accepting.IsCompleted);
    }
}
