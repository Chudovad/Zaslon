using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kordon.Contracts;

/// <summary>Sends messages as JSON preceded by its length.</summary>
public sealed class MessageStream(Stream stream) : IAsyncDisposable
{
    private const int MaximumLength = 4 * 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly SemaphoreSlim _writing = new(1, 1);

    public static byte[] Serialize<T>(T message) => JsonSerializer.SerializeToUtf8Bytes(message, Options);

    public Task WriteAsync<T>(T message, CancellationToken cancellationToken) =>
        WriteAsync(Serialize(message), cancellationToken);

    public async Task WriteAsync(byte[] body, CancellationToken cancellationToken)
    {
        var frame = new byte[sizeof(int) + body.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, body.Length);
        body.CopyTo(frame, sizeof(int));

        await _writing.WaitAsync(cancellationToken);
        try
        {
            await stream.WriteAsync(frame, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        finally
        {
            _writing.Release();
        }
    }

    /// <summary>Returns null when the other side has closed the connection.</summary>
    public async Task<T?> ReadAsync<T>(CancellationToken cancellationToken) where T : class
    {
        var header = new byte[sizeof(int)];
        if (await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken) < header.Length)
        {
            return null;
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is < 0 or > MaximumLength)
        {
            throw new InvalidDataException($"Invalid message length: {length}.");
        }

        var body = new byte[length];
        await stream.ReadExactlyAsync(body, cancellationToken);
        return JsonSerializer.Deserialize<T>(body, Options);
    }

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}
