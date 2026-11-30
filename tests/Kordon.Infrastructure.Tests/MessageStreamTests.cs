using Kordon.Contracts;
using Kordon.Domain.Settings;

namespace Kordon.Infrastructure.Tests;

public sealed class MessageStreamTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Messages_keep_their_type_and_order()
    {
        var memory = new MemoryStream();
        var stream = new MessageStream(memory);
        await stream.WriteAsync<ClientMessage>(new PauseMessage(15), Token);
        await stream.WriteAsync<ClientMessage>(new SaveSettingsMessage(new KordonSettings { IsConfirmed = true }), Token);
        memory.Position = 0;

        Assert.Equal(new PauseMessage(15), await stream.ReadAsync<ClientMessage>(Token));
        Assert.True(Assert.IsType<SaveSettingsMessage>(await stream.ReadAsync<ClientMessage>(Token)).Settings.IsConfirmed);
        Assert.Null(await stream.ReadAsync<ClientMessage>(Token));
    }

    [Fact]
    public async Task Huge_length_is_rejected()
    {
        var stream = new MessageStream(new MemoryStream([0xFF, 0xFF, 0xFF, 0x7F]));

        await Assert.ThrowsAsync<InvalidDataException>(() => stream.ReadAsync<ClientMessage>(Token));
    }
}
