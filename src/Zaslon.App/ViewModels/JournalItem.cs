using Zaslon.Domain.Journal;

namespace Zaslon.App.ViewModels;

internal sealed record JournalItem(string Time, string Message, bool IsWarning, bool IsError)
{
    public static JournalItem Create(JournalEntry entry) => new(
        entry.At.ToLocalTime().ToString("dd.MM HH:mm:ss"),
        entry.Message,
        entry.Level == JournalLevel.Warning,
        entry.Level == JournalLevel.Error);
}
