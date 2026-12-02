using Zaslon.Service;

var options = ServiceOptions.Parse(args);

if (args.Contains("--unblock"))
{
    return await ElevatedCommand.RunAsync(args, () => new UnblockCommand(options).RunAsync());
}

if (args.Contains("--uninstall"))
{
    return await ElevatedCommand.RunAsync(args, () => new UninstallCommand(options).RunAsync());
}

return await ServiceHost.RunAsync(options);
