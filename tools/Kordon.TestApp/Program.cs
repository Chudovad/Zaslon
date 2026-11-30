using Kordon.TestApp;

var options = TestAppOptions.Parse(args);
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

try
{
    ChildLauncher.Launch(options);
    using var probe = new NetworkProbe(options);
    var loop = new ProbeLoop(probe, options);
    await loop.RunAsync(cancellation.Token);
}
catch (OperationCanceledException)
{
}
