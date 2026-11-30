using System.Text.Json;
using Kordon.Contracts;
using Kordon.Domain.Journal;
using Kordon.Domain.Network;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.App.Services;

/// <summary>Keeps the connection with the service. Must be used on one thread.</summary>
internal sealed class ServiceClient(string pipeName) : IServiceClient
{
    private const string Unavailable = "Служба Kordon не отвечает.";

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(10);

    private readonly Queue<TaskCompletionSource<string?>> _requests = [];
    private MessageStream? _stream;

    public event Action? StatusChanged;

    public event Action? SettingsChanged;

    public event Action? AdaptersChanged;

    public event Action<IReadOnlyList<JournalEntry>>? JournalReceived;

    public ProtectionStatus? Status { get; private set; }

    public KordonSettings? Settings { get; private set; }

    public IReadOnlyList<NetworkAdapter> Adapters { get; private set; } = [];

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await ServeConnectionAsync(cancellationToken);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    public async Task<string?> SendAsync(ClientMessage message)
    {
        if (_stream is null)
        {
            return Unavailable;
        }

        var request = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _requests.Enqueue(request);
        try
        {
            await _stream.WriteAsync(message, CancellationToken.None);
            return await request.Task.WaitAsync(AnswerTimeout);
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            return Unavailable;
        }
    }

    private static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or TimeoutException or UnauthorizedAccessException or ObjectDisposedException
            or JsonException or InvalidDataException;

    private async Task ServeConnectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await KordonPipe.ConnectAsync(pipeName, ConnectTimeout, cancellationToken);
            _stream = stream;
            while (await stream.ReadAsync<ServerMessage>(cancellationToken) is { } message)
            {
                Accept(message);
            }
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            // The service is not running or has been restarted; the next attempt follows.
        }
        finally
        {
            LoseConnection();
        }
    }

    private void LoseConnection()
    {
        _stream = null;
        while (_requests.TryDequeue(out var request))
        {
            request.TrySetResult(Unavailable);
        }

        if (Status is not null)
        {
            Status = null;
            StatusChanged?.Invoke();
        }
    }

    private void Accept(ServerMessage message)
    {
        switch (message)
        {
            case StatusMessage status:
                Status = status.Status;
                StatusChanged?.Invoke();
                break;
            case SettingsMessage settings:
                Settings = settings.Settings;
                SettingsChanged?.Invoke();
                break;
            case AdaptersMessage adapters:
                Adapters = adapters.Adapters;
                AdaptersChanged?.Invoke();
                break;
            case JournalMessage journal:
                JournalReceived?.Invoke(journal.Entries);
                break;
            case CompletedMessage completed when _requests.TryDequeue(out var request):
                request.TrySetResult(completed.Error);
                break;
        }
    }
}
