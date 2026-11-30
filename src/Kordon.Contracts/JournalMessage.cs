using Kordon.Domain.Journal;

namespace Kordon.Contracts;

/// <summary>New journal entries, oldest first.</summary>
public sealed record JournalMessage(IReadOnlyList<JournalEntry> Entries) : ServerMessage;
