using Zaslon.Domain.Settings;

namespace Zaslon.Contracts;

public sealed record SaveSettingsMessage(ZaslonSettings Settings) : ClientMessage;
