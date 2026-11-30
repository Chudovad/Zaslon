using System.IO.Pipes;

namespace Kordon.Contracts;

public static class KordonPipe
{
    public const string ServiceName = "Kordon";

    /// <summary>A service run from a debug build does not interfere with the installed one.</summary>
    public const string DevelopmentName = "Kordon.Dev";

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
