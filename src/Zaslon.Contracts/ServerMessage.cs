using System.Text.Json.Serialization;

namespace Zaslon.Contracts;

/// <summary>What the service tells the window: everything on connection, then only changes.</summary>
[JsonDerivedType(typeof(StatusMessage), "status")]
[JsonDerivedType(typeof(SettingsMessage), "settings")]
[JsonDerivedType(typeof(AdaptersMessage), "adapters")]
[JsonDerivedType(typeof(JournalMessage), "journal")]
[JsonDerivedType(typeof(CompletedMessage), "completed")]
public abstract record ServerMessage;
