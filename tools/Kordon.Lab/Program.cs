using Kordon.Lab;

switch (args)
{
    case ["freeze" or "resume", var executable, var journal, ..]:
        await FreezeCommands.RunAsync(args[0], new TestAppLocator(executable), journal, args.ElementAtOrDefault(3));
        return 0;
    case ["status"]:
        new FirewallCommands().PrintStatus();
        return 0;
    case ["unblock"]:
        new FirewallCommands().Unblock();
        return 0;
    case ["block", var executable, .. var adapterIds]:
        new FirewallCommands().Block(new TestAppLocator(executable), adapterIds);
        return 0;
    default:
        Console.WriteLine("""
            Usage:
              Kordon.Lab freeze  <path to Kordon.TestApp.exe> <journal path> <seconds>
              Kordon.Lab resume  <path to Kordon.TestApp.exe> <journal path>
              Kordon.Lab status
              Kordon.Lab unblock
              Kordon.Lab block   <path to Kordon.TestApp.exe> [adapter id]...
            """);
        return 1;
}
