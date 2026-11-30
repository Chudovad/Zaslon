using Kordon.Application.Abstractions;
using Kordon.Application.Freezing;

namespace Kordon.Lab;

/// <summary>Freezes the TestApp tree and always resumes it after a time limit.</summary>
internal sealed class FreezeCommand(
    IProcessCatalog catalog, IProcessSuspender suspender, ProcessFreezer freezer, TestAppLocator locator)
{
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    public async Task RunAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        try
        {
            await HoldFrozenAsync(duration < MaximumDuration ? duration : MaximumDuration, cancellationToken);
        }
        finally
        {
            await ResumeAsync(CancellationToken.None);
        }
    }

    public async Task ResumeAsync(CancellationToken cancellationToken)
    {
        var count = freezer.Frozen.Count;
        await freezer.ResumeAllAsync(cancellationToken);
        Console.WriteLine($"resumed={count} left={freezer.Frozen.Count}");
    }

    /// <summary>Keeps polling, so processes that appear during the freeze are frozen too.</summary>
    private async Task HoldFrozenAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + duration;
        while (DateTime.UtcNow < deadline)
        {
            var targets = locator.Find(catalog.List());
            var frozen = await freezer.FreezeAsync(targets.Select(target => target.Identity), cancellationToken);
            foreach (var target in targets.Where(target => frozen.Contains(target.Identity)))
            {
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} frozen {target.Name} pid={target.Pid} " +
                    $"state={suspender.GetState(target.Identity)}");
            }

            await Task.Delay(PollInterval, cancellationToken);
        }
    }
}
