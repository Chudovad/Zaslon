using Kordon.Application.Freezing;
using Kordon.Infrastructure.Freezing;
using Kordon.Infrastructure.Windows.Processes;

namespace Kordon.Lab;

internal static class FreezeCommands
{
    public static async Task RunAsync(string name, TestAppLocator locator, string journalPath, string? seconds)
    {
        var suspender = new WindowsProcessSuspender();
        var freezer = new ProcessFreezer(suspender, new JsonFreezeJournal(journalPath));
        var command = new FreezeCommand(new WindowsProcessCatalog(), suspender, freezer, locator);

        await freezer.RecoverAsync(CancellationToken.None);
        Console.WriteLine($"recovered={freezer.Frozen.Count}");

        if (name == "freeze")
        {
            await command.RunAsync(TimeSpan.FromSeconds(int.Parse(seconds!)), CancellationToken.None);
        }
        else
        {
            await command.ResumeAsync(CancellationToken.None);
        }
    }
}
