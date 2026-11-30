using System.Text.Json;
using System.Text.Json.Serialization;
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Journal;

namespace Zaslon.Infrastructure.Storage;

/// <summary>Keeps recent entries in memory and appends all of them to a file of limited size.</summary>
public sealed class FileEventJournal : IEventJournal
{
    private const int MaximumRecent = 300;
    private const long MaximumFileSize = 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly Lock _lock = new();
    private readonly string _path;
    private readonly TimeProvider _timeProvider;
    private readonly Queue<JournalEntry> _recent;

    public FileEventJournal(string path, TimeProvider timeProvider)
    {
        _path = path;
        _timeProvider = timeProvider;
        _recent = new Queue<JournalEntry>(ReadRecent(path));
    }

    public event Action<JournalEntry>? Added;

    public IReadOnlyList<JournalEntry> Recent
    {
        get
        {
            lock (_lock)
            {
                return [.. _recent];
            }
        }
    }

    public void Write(JournalLevel level, string message)
    {
        var entry = new JournalEntry(_timeProvider.GetUtcNow(), level, message);
        lock (_lock)
        {
            _recent.Enqueue(entry);
            if (_recent.Count > MaximumRecent)
            {
                _recent.Dequeue();
            }

            Append(entry);
        }

        Added?.Invoke(entry);
    }

    private static IEnumerable<JournalEntry> ReadRecent(string path) =>
        File.Exists(path)
            ? File.ReadLines(path).TakeLast(MaximumRecent).Select(Parse).OfType<JournalEntry>()
            : [];

    private static JournalEntry? Parse(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<JournalEntry>(line, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>A full disk must not stop protection.</summary>
    private void Append(JournalEntry entry)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            RotateIfLarge();
            File.AppendAllText(_path, JsonSerializer.Serialize(entry, Options) + Environment.NewLine);
        }
        catch (IOException)
        {
        }
    }

    private void RotateIfLarge()
    {
        if (File.Exists(_path) && new FileInfo(_path).Length > MaximumFileSize)
        {
            File.Move(_path, _path + ".old", overwrite: true);
        }
    }
}
