using System.IO.Pipes;

namespace Kordon.App.Services;

/// <summary>Only one copy of the app runs for a user; a second one asks the first to show its window.</summary>
internal sealed class SingleInstance : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);

    private readonly NamedPipeServerStream _pipe;

    private SingleInstance(NamedPipeServerStream pipe) => _pipe = pipe;

    /// <summary>Returns null when another copy is running.</summary>
    public static SingleInstance? TryAcquire(string name)
    {
        try
        {
            const PipeOptions options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
            return new SingleInstance(new NamedPipeServerStream(
                GetPipeName(name), PipeDirection.In, maxNumberOfServerInstances: 1, PipeTransmissionMode.Byte, options));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void ShowRunning(string name)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(
                ".", GetPipeName(name), PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(ConnectTimeout);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // The other copy is closing or busy; there is nothing to show.
        }
    }

    public async Task ListenAsync(Action show, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await _pipe.WaitForConnectionAsync(cancellationToken);
                show();
            }
            catch (IOException)
            {
                // The other copy has already left.
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _pipe.Disconnect();
        }
    }

    public void Dispose() => _pipe.Dispose();

    private static string GetPipeName(string name) => $"{name}.App.{Environment.UserName}";
}
