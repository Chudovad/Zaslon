using System.Collections.ObjectModel;
using Kordon.App.Services;
using Kordon.Domain.Journal;

namespace Kordon.App.ViewModels;

/// <summary>Recent events, newest first.</summary>
internal sealed class JournalViewModel
{
    private const int MaximumCount = 500;

    private readonly IServiceClient _client;
    private bool _isOutdated;

    public JournalViewModel(IServiceClient client)
    {
        _client = client;
        client.StatusChanged += NoticeDisconnection;
        client.JournalReceived += Add;
    }

    public ObservableCollection<JournalItem> Items { get; } = [];

    /// <summary>After reconnection the service sends all recent entries again.</summary>
    private void NoticeDisconnection() => _isOutdated |= _client.Status is null;

    private void Add(IReadOnlyList<JournalEntry> entries)
    {
        if (_isOutdated)
        {
            Items.Clear();
            _isOutdated = false;
        }

        foreach (var entry in entries.TakeLast(MaximumCount))
        {
            Items.Insert(0, JournalItem.Create(entry));
        }

        while (Items.Count > MaximumCount)
        {
            Items.RemoveAt(Items.Count - 1);
        }
    }
}
