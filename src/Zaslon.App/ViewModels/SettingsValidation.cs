using Zaslon.Domain.Network;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

/// <summary>The service drops invalid entries silently, so they are found before sending.</summary>
internal static class SettingsValidation
{
    /// <summary>An address is trusted when two services agree.</summary>
    private const int MinimumServices = 2;

    public static string? FindError(ZaslonSettings settings)
    {
        var normalized = settings.Normalize();
        return FindDropped(settings.V4Services, normalized.V4Services)
            ?? FindDropped(settings.V6Services, normalized.V6Services)
            ?? FindDropped(settings.ProtectedHosts, normalized.ProtectedHosts)
            ?? FindShortage(settings);
    }

    private static string? FindDropped(IReadOnlyList<string> entered, IReadOnlyList<string> kept) =>
        entered.Except(kept, StringComparer.OrdinalIgnoreCase).FirstOrDefault() is { } dropped
            ? $"Неверный адрес: {dropped}"
            : null;

    private static string? FindShortage(ZaslonSettings settings) => settings switch
    {
        { V4Services.Count: < MinimumServices } => "Нужно не меньше двух сервисов IPv4: адрес подтверждают два одинаковых ответа",
        { CheckMode: CheckMode.ServicesOnly, ProtectedHosts.Count: 0 } => "Для этой проверки нужен хотя бы один защищаемый сервис",
        _ => null,
    };
}
