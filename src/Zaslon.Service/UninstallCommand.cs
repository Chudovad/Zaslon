using Zaslon.Application.Abstractions;

namespace Zaslon.Service;

/// <summary>
/// Prepares the removal of Zaslon: lifts all blocks, then removes the window from autostart.
/// If not every block is lifted, the removal has to stop: nothing would be left to lift them with.
/// </summary>
internal sealed class UninstallCommand(ServiceOptions options, IServicePlatform platform)
{
    public async Task<int> RunAsync()
    {
        var exitCode = await new UnblockCommand(options, platform).RunAsync();
        if (exitCode == 0)
        {
            foreach (var failure in platform.CreateAutostartCleaner().RemoveAll())
            {
                Console.WriteLine(failure);
            }
        }

        return exitCode;
    }
}
