using Kordon.App.ViewModels;
using Kordon.Domain.Journal;

namespace Kordon.App.Tests;

public sealed class JournalViewModelTests
{
    [Fact]
    public void Newest_is_first_and_reconnection_does_not_repeat_entries()
    {
        var client = new FakeServiceClient();
        var journal = new JournalViewModel(client);
        var first = new JournalEntry(DateTimeOffset.UnixEpoch, JournalLevel.Information, "первая");
        var second = first with { Message = "вторая" };

        client.Receive(first, second);
        client.Receive(status: null);
        Assert.Equal(2, journal.Items.Count);

        client.Receive(Statuses.Safe);
        client.Receive(first, second);
        Assert.Equal(["вторая", "первая"], journal.Items.Select(item => item.Message));
    }
}
