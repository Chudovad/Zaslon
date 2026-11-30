using Kordon.Application.Freezing;
using Kordon.Infrastructure.Freezing;
using Kordon.Infrastructure.Windows.Processes;
using Kordon.Lab;

if (args.Length < 3)
{
    Console.WriteLine("Usage: Kordon.Lab freeze|resume <path to Kordon.TestApp.exe> <journal path> [seconds]");
    return 1;
}

var locator = new TestAppLocator(args[1]);
var suspender = new WindowsProcessSuspender();
var freezer = new ProcessFreezer(suspender, new JsonFreezeJournal(args[2]));
var command = new FreezeCommand(new WindowsProcessCatalog(), suspender, freezer, locator);

await freezer.RecoverAsync(CancellationToken.None);
Console.WriteLine($"recovered={freezer.Frozen.Count}");

switch (args[0])
{
    case "freeze":
        await command.RunAsync(TimeSpan.FromSeconds(int.Parse(args[3])), CancellationToken.None);
        return 0;
    case "resume":
        await command.ResumeAsync(CancellationToken.None);
        return 0;
    default:
        Console.WriteLine($"Unknown command: {args[0]}");
        return 1;
}
