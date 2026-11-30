using Kordon.Domain.Settings;

namespace Kordon.Contracts;

public sealed record SettingsMessage(KordonSettings Settings) : ServerMessage;
