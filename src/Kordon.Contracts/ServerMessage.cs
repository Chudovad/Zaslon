using System.Text.Json.Serialization;
using Kordon.Domain.Journal;
using Kordon.Domain.Network;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.Contracts;

/// <summary>What the service tells the window: everything on connection, then only changes.</summary>
[JsonDerivedType(typeof(StatusMessage), "status")]
[JsonDerivedType(typeof(SettingsMessage), "settings")]
[JsonDerivedType(typeof(AdaptersMessage), "adapters")]
[JsonDerivedType(typeof(JournalMessage), "journal")]
[JsonDerivedType(typeof(CompletedMessage), "completed")]
public abstract record ServerMessage;

public sealed record StatusMessage(ProtectionStatus Status) : ServerMessage;

public sealed record SettingsMessage(KordonSettings Settings) : ServerMessage;

public sealed record AdaptersMessage(IReadOnlyList<NetworkAdapter> Adapters) : ServerMessage;

/// <summary>New journal entries, oldest first.</summary>
public sealed record JournalMessage(IReadOnlyList<JournalEntry> Entries) : ServerMessage;

/// <summary>The answer to every client message, in their order.</summary>
/// <param name="Error">Null when the request has been carried out.</param>
public sealed record CompletedMessage(string? Error) : ServerMessage;
