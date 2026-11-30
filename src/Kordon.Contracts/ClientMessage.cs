using System.Text.Json.Serialization;
using Kordon.Domain.Settings;

namespace Kordon.Contracts;

/// <summary>What the window asks the service to do.</summary>
[JsonDerivedType(typeof(ActivateMessage), "activate")]
[JsonDerivedType(typeof(PauseMessage), "pause")]
[JsonDerivedType(typeof(TurnOffMessage), "turnOff")]
[JsonDerivedType(typeof(CheckNowMessage), "checkNow")]
[JsonDerivedType(typeof(SaveSettingsMessage), "saveSettings")]
public abstract record ClientMessage;

/// <summary>Turns protection on or ends a pause.</summary>
public sealed record ActivateMessage : ClientMessage;

/// <param name="Minutes">Null pauses until restart.</param>
public sealed record PauseMessage(int? Minutes) : ClientMessage;

public sealed record TurnOffMessage : ClientMessage;

public sealed record CheckNowMessage : ClientMessage;

public sealed record SaveSettingsMessage(KordonSettings Settings) : ClientMessage;
