using Zaslon.Application.Freezing;
using Zaslon.Domain.Processes;

namespace Zaslon.Application.Tests.Freezing;

/// <summary>Runs for both kinds of suspension: see <see cref="FakeSuspender"/>.</summary>
public abstract class ProcessFreezerTests
{
    private static readonly ProcessIdentity First = new(10, DateTimeOffset.UnixEpoch);
    private static readonly ProcessIdentity Second = new(11, DateTimeOffset.UnixEpoch);

    private readonly FakeSuspender _suspender;
    private readonly FakeJournal _journal = new();
    private readonly ProcessFreezer _freezer;

    protected ProcessFreezerTests(bool suspensionsAddUp)
    {
        _suspender = new FakeSuspender(suspensionsAddUp);
        _freezer = new ProcessFreezer(_suspender, _journal);
        _suspender.Start(First);
        _suspender.Start(Second);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Journal_is_written_before_suspending()
    {
        _suspender.OnSuspend = identity => Assert.Contains(identity, _journal.Saved);

        await _freezer.FreezeAsync([First, Second], Token);

        Assert.Equal(2, _suspender.SuspendCalls);
    }

    [Fact]
    public async Task Process_is_never_suspended_twice()
    {
        await _freezer.FreezeAsync([First, First], Token);
        await _freezer.FreezeAsync([First], Token);

        Assert.Equal(1, _suspender.GetSuspendCount(First));
    }

    [Fact]
    public async Task Failed_freeze_leaves_the_journal()
    {
        _suspender.Refused.Add(Second);

        var frozen = await _freezer.FreezeAsync([First, Second], Token);

        Assert.Equal([First], frozen);
        Assert.Equal([First], _journal.Saved);
    }

    [Fact]
    public async Task Resuming_clears_the_journal()
    {
        await _freezer.FreezeAsync([First], Token);
        await _freezer.ResumeAllAsync(Token);

        Assert.Equal(0, _suspender.GetSuspendCount(First));
        Assert.Empty(_journal.Saved);
    }

    [Fact]
    public async Task Process_that_cannot_be_resumed_stays_in_the_journal()
    {
        await _freezer.FreezeAsync([First], Token);
        _suspender.Refused.Add(First);
        await _freezer.ResumeAllAsync(Token);

        Assert.Equal([First], _journal.Saved);
    }

    [Fact]
    public async Task Exited_process_is_dropped_on_resume()
    {
        await _freezer.FreezeAsync([First], Token);
        _suspender.Exit(First);
        await _freezer.ResumeAllAsync(Token);

        Assert.Empty(_journal.Saved);
    }

    [Fact]
    public async Task Crash_in_the_middle_of_a_freeze_is_recovered()
    {
        var gone = new ProcessIdentity(12, DateTimeOffset.UnixEpoch);
        _suspender.TrySuspend(First);
        _journal.Saved = [First, Second, gone];

        await _freezer.RecoverAsync(Token);

        Assert.Equal([First, Second], _freezer.Frozen);
        Assert.Equal(1, _suspender.GetSuspendCount(First));
        Assert.Equal(1, _suspender.GetSuspendCount(Second));
        Assert.Equal([First, Second], _journal.Saved);
    }
}
