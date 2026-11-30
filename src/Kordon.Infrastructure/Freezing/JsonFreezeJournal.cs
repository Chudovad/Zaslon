using System.Text.Json;
using Kordon.Application.Abstractions;
using Kordon.Domain.Processes;

namespace Kordon.Infrastructure.Freezing;

/// <summary>Stores the journal as JSON, replacing the file atomically.</summary>
public sealed class JsonFreezeJournal(string path) : IFreezeJournal
{
    private readonly string _temporaryPath = path + ".tmp";

    public async Task<IReadOnlyCollection<ProcessIdentity>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<ProcessIdentity>>(stream, cancellationToken: cancellationToken) ?? [];
    }

    public async Task SaveAsync(IReadOnlyCollection<ProcessIdentity> processes, CancellationToken cancellationToken)
    {
        await using (var stream = File.Create(_temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, processes, cancellationToken: cancellationToken);
            stream.Flush(flushToDisk: true);
        }

        File.Move(_temporaryPath, path, overwrite: true);
    }
}
