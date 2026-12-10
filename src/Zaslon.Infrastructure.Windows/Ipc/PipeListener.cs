using Zaslon.Application.Abstractions;

namespace Zaslon.Infrastructure.Windows.Ipc;

internal sealed class PipeListener(SecurePipeFactory pipes) : IClientListener
{
    public async Task<Stream> AcceptAsync(CancellationToken cancellationToken)
    {
        var pipe = pipes.Create();
        try
        {
            await pipe.WaitForConnectionAsync(cancellationToken);
            return pipe;
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }
}
