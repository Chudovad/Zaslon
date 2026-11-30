using Zaslon.Domain.Journal;

namespace Zaslon.Contracts;

/// <summary>New journal entries, oldest first.</summary>
public sealed record JournalMessage(IReadOnlyList<JournalEntry> Entries) : ServerMessage;
