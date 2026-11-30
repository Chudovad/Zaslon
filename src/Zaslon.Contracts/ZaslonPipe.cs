using System.IO.Pipes;

namespace Zaslon.Contracts;

public static class ZaslonPipe
{
    public const string ServiceName = "Zaslon";

    /// <summary>A service run from a debug build does not interfere with the installed one.</summary>
    public const string DevelopmentName = "Zaslon.Dev";

    public static async Task<MessageStream> ConnectAsync(string name, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await pipe.ConnectAsync(timeout, cancellationToken);
            return new MessageStream(pipe);
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }
}
