using Kordon.Domain.Settings;

namespace Kordon.Contracts;

public sealed record SaveSettingsMessage(KordonSettings Settings) : ClientMessage;
