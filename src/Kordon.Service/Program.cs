using Kordon.Service;

var options = ServiceOptions.Parse(args);

if (args.Contains("--unblock"))
{
    return await new UnblockCommand(options).RunAsync();
}

return await ServiceHost.RunAsync(options);
