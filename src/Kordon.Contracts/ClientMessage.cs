using System.Text.Json.Serialization;

namespace Kordon.Contracts;

/// <summary>What the window asks the service to do.</summary>
[JsonDerivedType(typeof(ActivateMessage), "activate")]
[JsonDerivedType(typeof(PauseMessage), "pause")]
[JsonDerivedType(typeof(TurnOffMessage), "turnOff")]
[JsonDerivedType(typeof(CheckNowMessage), "checkNow")]
[JsonDerivedType(typeof(SaveSettingsMessage), "saveSettings")]
public abstract record ClientMessage;
