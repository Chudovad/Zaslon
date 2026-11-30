using Zaslon.Domain.Settings;

namespace Zaslon.Contracts;

public sealed record SettingsMessage(ZaslonSettings Settings) : ServerMessage;
