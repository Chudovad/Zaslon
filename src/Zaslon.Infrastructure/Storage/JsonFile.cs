using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zaslon.Infrastructure.Storage;

/// <summary>A JSON file that is replaced atomically and keeps its previous version as a backup.</summary>
public sealed class JsonFile<T>(string path) where T : class
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _backupPath = path + ".bak";
    private readonly string _temporaryPath = path + ".tmp";

    /// <summary>Returns null when nothing was saved. A damaged file is read from the backup.</summary>
    public async Task<T?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return await ReadAsync(_backupPath, cancellationToken);
        }

        try
        {
            return await ReadAsync(path, cancellationToken);
        }
        catch (JsonException) when (File.Exists(_backupPath))
        {
            return await ReadAsync(_backupPath, cancellationToken);
        }
    }

    /// <summary>Returns only after the data has reached the disk.</summary>
    public async Task SaveAsync(T value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await using (var stream = File.Create(_temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, value, Options, cancellationToken);
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(path))
        {
            File.Replace(_temporaryPath, path, _backupPath);
        }
        else
        {
            File.Move(_temporaryPath, path);
        }
    }

    private static async Task<T?> ReadAsync(string source, CancellationToken cancellationToken)
    {
        if (!File.Exists(source))
        {
            return null;
        }

        await using var stream = File.OpenRead(source);
        return await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken);
    }
}
